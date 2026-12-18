using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentToolSnapshotReader(AgentSessionToolPorts? sessionTools, AgentToolSessionGate session,
    AgentToolReadPolicy readPolicy)
{
    internal async Task<AgentToolInvocationResult> InvokeQuerySnapshotAsync(AgentPrincipal? principal,
        AgentInvocationContext? context, AgentOutputDestination? destination, AgentOutputDataScope? outputScope,
        string name, string? argumentsJson, CancellationToken cancellationToken)
    {
        if (!TryParseQuerySnapshotArguments(name, argumentsJson, out var resultIndex, out var skip, out var limit))
            return AgentToolInvocationResult.Failure(InvalidArguments);
        if (!session.IsSessionCallBound(principal, context, destination, outputScope, name, out var scope) ||
            scope.Permissions?.DataSending.MongoDocuments != true || scope.WorkspaceContext is not { } workspace)
            return AgentToolInvocationResult.Failure(PermissionDenied);
        if (await readPolicy.ValidateQuerySnapshotReleaseAsync(principal!, context!, destination!, outputScope, name,
                workspace, cancellationToken).ConfigureAwait(false) is { } denial)
            return denial;

        var json = SnapshotJson(name, workspace.QueryExecution, resultIndex, skip, limit, out var failure, cancellationToken);
        if (json is null) return AgentToolInvocationResult.Failure(failure!);
        return AgentToolInvocationResult.SuccessWorkspaceContext(json, workspace);
    }

    /// <summary>
    /// Data of get_query_results/get_query_diagnostics over a captured execution, after the gates; null with the error code
    /// when the arguments or the size refuse it. Also used by KapiLab to build datasets from the same handler output.
    /// </summary>
    internal static string? SnapshotJson(string name, AgentQueryExecutionSnapshot? execution, int resultIndex, int skip, int limit,
        out string? failure, CancellationToken cancellationToken = default)
    {
        failure = null;
        string json;
        if (name == GetQueryDiagnosticsToolName)
        {
            // Logs can contain document values, hence the same opt-in and connection gate as results.
            var messages = BoundedDiagnostic(execution?.Messages ?? "", out var messagesTruncated);
            var errors = BoundedDiagnostic(execution?.Errors ?? "", out var errorsTruncated);
            json = JsonSerializer.Serialize(new
            {
                available = execution is not null, executionId = execution?.ExecutionId.ToString("D"),
                tabId = execution?.TabId, status = execution?.Status, errorCode = execution?.ErrorCode,
                messages, errors, durationMs = execution?.Duration.TotalMilliseconds ?? 0,
                truncated = messagesTruncated || errorsTruncated
            }, SerializerOptions);
        }
        else
        {
            if (execution is not null && resultIndex >= execution.Results.Count &&
                (execution.Results.Count != 0 || resultIndex != 0))
                { failure = InvalidArguments; return null; }
            var set = execution?.Results.ElementAtOrDefault(resultIndex);
            var selected = new List<string>();
            var truncated = false;
            var values = set?.ValuesEjson;
            foreach (var value in values?.Skip(skip).Take(limit) ?? [])
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Never split Extended JSON or silently convert BSON values to presentation strings.
                if (JsonSerializer.SerializeToUtf8Bytes(value).Length > MaximumOutputBytes - 4096 ||
                    JsonSerializer.SerializeToUtf8Bytes(selected.Append(value)).Length > MaximumOutputBytes - 4096)
                {
                    if (selected.Count == 0) { failure = ResultTooLarge; return null; }
                    truncated = true;
                    break;
                }
                selected.Add(value);
            }
            json = JsonSerializer.Serialize(new
            {
                available = execution is not null, executionId = execution?.ExecutionId.ToString("D"),
                tabId = execution?.TabId, resultIndex, resultSetCount = execution?.Results.Count ?? 0,
                results = selected, hasMore = values is not null && skip + selected.Count < values.Count,
                truncated, sourceTruncated = set?.IsTruncated ?? false
            }, SerializerOptions);
        }
        if (Utf8ByteCount(json) > MaximumOutputBytes) { failure = ResultTooLarge; return null; }
        return json;
    }

    /// <summary>The handler's own argument check (also used by KapiLab to simulate the tool over a synthetic execution).</summary>
    internal static bool TryParseQuerySnapshotArguments(string name, string? json, out int resultIndex,
        out int skip, out int limit)
    {
        resultIndex = 0; skip = 0; limit = 20;
        if (name == GetQueryDiagnosticsToolName) return IsClosedEmptyObject(json);
        if (json is null || Utf8ByteCount(json) > MaximumInputBytes) return false;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
            if (document.RootElement.ValueKind != JsonValueKind.Object) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (!seen.Add(property.Name) || !property.Value.TryGetInt32(out var value)) return false;
                switch (property.Name)
                {
                    case "resultIndex" when value is >= 0 and <= 9999: resultIndex = value; break;
                    case "skip" when value is >= 0 and <= 100000: skip = value; break;
                    case "limit" when value is >= 1 and <= 100: limit = value; break;
                    default: return false;
                }
            }
            return true;
        }
        catch (JsonException) { return false; }
        catch (InvalidOperationException) { return false; }
    }

    private static string BoundedDiagnostic(string value, out bool truncated)
    {
        const int maximumBytes = 16_000;
        truncated = Utf8ByteCount(value) > maximumBytes;
        // Redact before cutting: a delimiter needed to recognize a secret may follow the byte limit.
        // A redaction failure must propagate to the registry rather than release any original text.
        var redacted = AgentSecretRedaction.Redact(value) ?? "";
        if (Utf8ByteCount(redacted) <= maximumBytes) return redacted;

        truncated = true;
        var builder = new StringBuilder();
        var bytes = 0;
        foreach (var rune in redacted.EnumerateRunes())
        {
            if (bytes + rune.Utf8SequenceLength > maximumBytes) break;
            builder.Append(rune);
            bytes += rune.Utf8SequenceLength;
        }
        return builder.ToString();
    }

    internal AgentToolInvocationResult InvokeWorkspaceContext(
        AgentPrincipal? principal, AgentInvocationContext? context, AgentOutputDestination? destination,
        AgentOutputDataScope? outputScope, string? argumentsJson, CancellationToken cancellationToken)
    {
        if (!IsClosedEmptyObject(argumentsJson)) return AgentToolInvocationResult.Failure(InvalidArguments);
        if (!session.IsSessionCallBound(principal, context, destination, outputScope, GetWorkspaceContextToolName, out var scope) ||
            scope.WorkspaceContext is not { } snapshot)
            return AgentToolInvocationResult.Failure(PermissionDenied);
        cancellationToken.ThrowIfCancellationRequested();

        var permissions = scope.Permissions!;
        var exclusions = permissions.Workspace?.Exclusions ?? [];
        var workspace = string.Empty;
        var hasWorkspace = permissions.Workspace?.UseFilesFolder == true &&
            AgentWorkspacePaths.TryGetWorkspaceRoot(snapshot.WorkspaceFolder, out workspace, sessionTools?.PathProbe);
        var workspaceFolder = hasWorkspace && workspace.Length <= 1_024 ? workspace : null;

        WorkspaceActiveFile? active = null;
        if (permissions.DataSending?.ActiveFile == true && (snapshot.ActiveFilePath is not null || snapshot.ActiveFileName is not null))
        {
            string? relative = null;
            var inside = false;
            var excluded = false;
            if (snapshot.ActiveFilePath is { } activePath)
            {
                if (hasWorkspace &&
                    AgentWorkspacePaths.TryResolveInside(workspace, activePath, exclusions, out _, out var resolved, out _, sessionTools?.PathProbe))
                {
                    inside = true;
                    if (resolved.Length <= 1_024) relative = resolved;
                }
                else
                {
                    // Exclusions apply by the real path, inside the workspace or not (e.g. an open ".env" elsewhere).
                    var check = AgentWorkspacePaths.CheckFile(activePath, hasWorkspace ? workspace : null, exclusions, sessionTools?.PathProbe);
                    excluded = check is AgentWorkspacePathError.Excluded or AgentWorkspacePathError.InvalidExclusion;
                    // A lexical path below the root is not enough when a link or junction prevents proving the
                    // actual target. Keep the context response fail-closed instead of describing it as in-workspace.
                    inside = hasWorkspace && check != AgentWorkspacePathError.LinkTraversal &&
                        AgentWorkspacePaths.IsStrictlyInside(activePath, workspace);
                }
            }
            // An excluded file keeps only the fact that it is excluded; outside the workspace only its name is given.
            var name = excluded ? null : CleanSessionName(snapshot.ActiveFileName ?? Path.GetFileName(snapshot.ActiveFilePath));
            active = new WorkspaceActiveFile(name, relative, inside, excluded);
        }

        WorkspaceTab? tab = null;
        if (permissions.DataSending?.TabMetadata == true &&
            (snapshot.ConnectionId is not null || snapshot.ConnectionName is not null))
        {
            var connectionId = Guid.TryParse(snapshot.ConnectionId, out var parsed) && parsed != Guid.Empty ? parsed : (Guid?)null;
            var inScope = connectionId is { } id && scope.AllowsConnection(id);
            // A connection outside the turn plan is not described at all (name, id, database and collection omitted).
            var database = inScope ? CleanSessionName(snapshot.DatabaseName) : null;
            tab = inScope
                ? new WorkspaceTab(connectionId!.Value.ToString("D"), CleanSessionName(snapshot.ConnectionName), database,
                    database is null ? null : CleanSessionName(snapshot.CollectionName), true)
                : new WorkspaceTab(null, null, null, null, false);
        }

        var json = JsonSerializer.Serialize(new WorkspaceContextResponse(workspaceFolder, active, tab),
            SessionSerializerOptions);
        if (Utf8ByteCount(json) > MaximumOutputBytes) return AgentToolInvocationResult.Failure(ResultTooLarge);
        cancellationToken.ThrowIfCancellationRequested();
        return AgentToolInvocationResult.SuccessWorkspaceContext(json, snapshot);
    }

    /// <summary>Best-effort redaction of free text (names can carry secrets); invalid or failing text is omitted.</summary>
    private static string? CleanSessionName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 255 || name.Any(char.IsControl)) return null;
        try
        {
            var redacted = AgentSecretRedaction.Redact(name.Trim());
            return redacted is { Length: > 0 and <= 255 } ? redacted : null;
        }
        catch (AgentRuntimeException)
        {
            return null;
        }
    }
}
