using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceAuditTools(WorkspaceService workspace)
{
    internal Task<IReadOnlyList<AuditEntry>> LoadAsync(CancellationToken cancellationToken) =>
        workspace.GetRecentAuditAsync(cancellationToken: cancellationToken);

    internal async Task ExportAsync(string path)
    {
        var entries = await workspace.GetRecentAuditAsync(500);
        var json = AuditJsonSerializer.Serialize(entries);
        await workspace.WriteNewTextExportAsync(path, json);
    }

    internal Task RecordAsync(string action, ConnectionProfile? profile, string? database, string? collection, string summary) =>
        workspace.SaveAuditAsync(AuditEntry.Create(action, profile?.Id, database, collection, summary));
}
