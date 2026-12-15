using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceExplorerIndexDrop(
    WorkspaceService workspace,
    IEnumerable<ExplorerNodeViewModel> roots,
    Action<string> publishStatus)
{
    internal async Task DropAsync(ExplorerNodeViewModel node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.Index is null || node.Collection is null || node.Parent?.Kind != ExplorerNodeKind.Indexes)
            throw new InvalidOperationException(LocalizationViewModel.Current.Resolve("openIndexRequired"));

        // Snapshot all operation inputs before the first await. Explorer selection may change while metadata loads.
        var profile = node.Profile with { };
        var database = node.Database;
        var collection = node.Collection;
        var indexName = node.Index.Name;
        var indexesNode = node.Parent!;
        var request = new IndexDropRequest(database, collection, indexName).Validate();
        var dropAttempted = false;
        var auditAttempted = false;
        IReadOnlyList<string>? before = null;

        try
        {
            profile.EnsureWriteAllowed();
            EnsureExplorerIndexTargetIsLive(node, profile);

            before = await workspace.GetIndexesAsync(profile, database, collection);
            if (!ContainsIndexName(before, indexName))
                throw new InvalidOperationException(LocalizationViewModel.Current.Resolve("indexRefreshFailed"));

            // Disconnect/profile replacement during the pre-read cancels the pending action before dispatch.
            EnsureExplorerIndexTargetIsLive(node, profile);
            dropAttempted = true;
            await workspace.DropIndexAsync(profile, request);

            IReadOnlyList<string>? after = null;
            string? refreshError = null;
            try
            {
                // Re-read through the direct service for the captured namespace; do not follow current selection.
                after = await workspace.GetIndexesAsync(profile, database, collection);
            }
            catch (Exception exception)
            {
                refreshError = DesktopOperationErrorMessages.Describe(exception);
            }

            auditAttempted = true;
            var auditRecorded = await RecordExplorerIndexDropAuditAsync(profile, database, collection, indexName, before, after);
            if (after is null)
            {
                publishStatus(auditRecorded
                    ? LocalizationViewModel.Current.Format("indexMutationRefreshFailed", indexName, refreshError ?? LocalizationViewModel.Current.Resolve("indexRefreshFailed"))
                    : LocalizationViewModel.Current.Format("indexRefreshAndAuditFailed", indexName, refreshError ?? LocalizationViewModel.Current.Resolve("indexRefreshFailed")));
                return;
            }

            if (ContainsIndexName(after, indexName))
            {
                publishStatus(auditRecorded
                    ? LocalizationViewModel.Current.Format("indexMutationRefreshFailed", indexName, LocalizationViewModel.Current.Resolve("indexRefreshFailed"))
                    : LocalizationViewModel.Current.Format("indexRefreshAndAuditFailed", indexName, LocalizationViewModel.Current.Resolve("indexRefreshFailed")));
                return;
            }

            // Update the originating tree node only; another selected node/collection is left untouched.
            if (indexesNode.Children.Remove(node))
            {
                node.Invalidate();
            }

            if (!auditRecorded)
            {
                publishStatus(LocalizationViewModel.Current.Format("auditNotRecorded", LocalizationViewModel.Current.Resolve("indexAudit")));
                return;
            }

            publishStatus(LocalizationViewModel.Current.Format("indexRemovedExplorer", indexName));
        }
        catch (Exception exception)
        {
            if (dropAttempted && !auditAttempted)
            {
                var auditRecorded = await RecordExplorerIndexDropAuditAsync(profile, database, collection, indexName, before, null);
                var detail = DesktopOperationErrorMessages.Describe(exception);
                publishStatus(auditRecorded
                    ? LocalizationViewModel.Current.Format("indexMutationRefreshFailed", indexName, detail)
                    : LocalizationViewModel.Current.Format("indexRefreshAndAuditFailed", indexName, detail));
            }
            else
            {
                publishStatus(DesktopOperationErrorMessages.Describe(exception));
            }

            throw;
        }
    }

    private void EnsureExplorerIndexTargetIsLive(ExplorerNodeViewModel node, ConnectionProfile capturedProfile)
    {
        if (!node.Root.IsConnected
            || !roots.Any(root => ReferenceEquals(root, node.Root) && root.Profile == capturedProfile && root.IsConnected))
        {
            throw new InvalidOperationException(LocalizationViewModel.Current.Resolve("targetChangedReopen"));
        }
    }

    private async Task<bool> RecordExplorerIndexDropAuditAsync(
        ConnectionProfile profile,
        string database,
        string collection,
        string indexName,
        IReadOnlyList<string>? before,
        IReadOnlyList<string>? after)
    {
        try
        {
            static string State(IReadOnlyList<string>? definitions, string name) => definitions is null
                ? "unknown"
                : definitions.Any(definition => HasIndexName(definition, name)) ? "present=true" : "present=false";

            await workspace.SaveAuditAsync(AuditEntry.Create(
                "index.drop",
                profile.Id,
                database,
                collection,
                LocalizationViewModel.Current.Format("indexAuditSummary", indexName, State(before, indexName), State(after, indexName))));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool ContainsIndexName(IEnumerable<string> definitions, string name) =>
        definitions.Any(definition => HasIndexName(definition, name));

    private static bool HasIndexName(string definition, string name)
    {
        try
        {
            using var document = JsonDocument.Parse(definition);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("name", out var indexName)
                && string.Equals(indexName.GetString(), name, StringComparison.Ordinal);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
