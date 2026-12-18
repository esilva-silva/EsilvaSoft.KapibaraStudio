using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Per-session channel rules (ADR-056). The scope is found by the authenticated principal only: tool arguments, client
/// names and model text never select it. A principal of a per-session channel sees exactly the tools of its current
/// turn plan and the connections of <see cref="AgentTurnPlan.AllowedConnectionIds"/>; every other principal never sees
/// a per-session tool.
/// </summary>
internal sealed class AgentToolSessionGate(AgentToolCatalog catalog, AgentSessionToolPorts? sessionTools,
    AgentToolExecution execution)
{
    internal bool IsExposedToPrincipal(AgentPrincipal? principal, string? name, AgentInvocationContext? context,
        AgentOutputDestination? destination, AgentOutputDataScope? outputScope)
    {
        var scope = catalog.SessionScopeOf(principal);
        // A session channel is authorized only through its active scope: an orphan (crash, kill, closed session) is
        // denied even when external MCP clients are enabled.
        if (principal is { IsSessionChannel: true } && scope is null) return false;
        if (IsSessionTool(name))
            return scope?.Exposes(name) == true ||
                name is CreateWorkspaceFileToolName or GetWorkspaceContextToolName or GetCachedSchemaToolName or ProposeFileEditToolName or GetQueryResultsToolName or GetQueryDiagnosticsToolName or ReadWorkspaceFileToolName &&
                IsSessionCallBound(principal, context, destination, outputScope, name, out _);
        if (principal?.Origin == AgentPrincipalOrigin.Internal && context?.SessionId is { } sessionId &&
            context.TurnId is { } turnId && sessionTools?.NativeChatTurnScopes?.Find(sessionId, turnId) is { } native)
            return !native.Plan.IsBlocked && native.Permissions.IsWellFormed &&
                string.Equals(native.Permissions.ProviderId, native.ProviderId, StringComparison.Ordinal) &&
                IsConsentSatisfied(native.ProviderId, native.Permissions) &&
                (!AgentProductToolNames.ReadTools.Contains(name!, StringComparer.Ordinal) ||
                 native.Permissions.EnabledReadTools?.Contains(name!, StringComparer.Ordinal) == true) &&
                native.Plan.ProductTools.Contains(name!, StringComparer.Ordinal) &&
                string.Equals(native.ProviderId, context.ProviderId, StringComparison.Ordinal) &&
                (!AgentProductToolNames.IsMongoDocumentRead(name!) ||
                 (native.ProviderId is AgentProviderIds.GitHubCopilotSubscription or "local") &&
                 native.Permissions.DataSending.MongoDocuments &&
                 catalog.InProcessExposureFor(native.ProviderId)?.Exposes(name!) == true);
        return scope is null || scope.Exposes(name);
    }

    internal bool IsConnectionInSessionScope(AgentPrincipal? principal, AgentInvocationContext? context,
        Guid connectionId)
    {
        if (catalog.SessionScopeOf(principal) is { } scope) return scope.AllowsConnection(connectionId);
        if (principal is { IsSessionChannel: true }) return false;
        if (principal?.Origin == AgentPrincipalOrigin.Internal && context?.SessionId is { } sessionId &&
            context.TurnId is { } turnId && sessionTools?.NativeChatTurnScopes?.Find(sessionId, turnId) is { } native)
            return (native.Plan.AllowedConnectionIds is null || native.Plan.AllowedConnectionIds.Contains(connectionId)) &&
                (native.Permissions.ConnectionScope != AgentConnectionScope.Selected ||
                 native.Permissions.SelectedConnectionIds?.Contains(connectionId) == true);
        return true;
    }

    internal AgentToolInvocationResult? SessionConnectionDenial(AgentPrincipal? principal, string? name, string? argumentsJson)
    {
        if (catalog.SessionScopeOf(principal) is not { } scope) return null;
        if (!scope.Exposes(name))
            return AgentToolInvocationResult.Failure(UnknownTool);
        if (argumentsJson is null || Utf8ByteCount(argumentsJson) > MaximumInputBytes) return null;
        try
        {
            using var document = JsonDocument.Parse(argumentsJson, new JsonDocumentOptions { MaxDepth = 8 });
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("connectionId", out var raw) && raw.ValueKind == JsonValueKind.String &&
                Guid.TryParseExact(raw.GetString(), "D", out var connectionId) && !scope.AllowsConnection(connectionId))
                return AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PermissionMissing);
        }
        catch (JsonException)
        {
            // The handler rejects malformed arguments with its own typed error.
        }
        return null;
    }

    internal bool IsSessionCallBound(AgentPrincipal? principal, AgentInvocationContext? context,
        AgentOutputDestination? destination, AgentOutputDataScope? outputScope, string name,
        out AgentMcpSessionScope scope)
    {
        scope = null!;
        if (principal is null || !IsCompleteInvocationContext(context) || destination is null ||
            !IsValidDestination(destination, context!) || outputScope != AgentToolOutputScopes.For(name))
            return false;

        if (catalog.SessionScopeOf(principal) is { } found)
        {
            if (!found.Exposes(name) || found.Permissions is null) return false;
            scope = found;
            return true;
        }

        // Native chat receives only the explicitly planned session tools from its exact active runtime turn.
        if (name is not (CreateWorkspaceFileToolName or GetWorkspaceContextToolName or GetCachedSchemaToolName or ProposeFileEditToolName or GetQueryResultsToolName or GetQueryDiagnosticsToolName or ReadWorkspaceFileToolName) ||
            principal.Origin != AgentPrincipalOrigin.Internal ||
            !NativeDestinationMatches(destination, context!.ProviderId!) || context.SessionId is not { } sessionId ||
            context.TurnId is not { } turnId || sessionTools?.NativeChatTurnScopes?.Find(sessionId, turnId) is not { } native ||
            !string.Equals(native.ProviderId, context.ProviderId, StringComparison.Ordinal) ||
            !NativeDestinationMatches(destination, native.ProviderId) ||
            !native.Plan.ProductTools.Contains(name, StringComparer.Ordinal) || native.Plan.IsBlocked ||
            !native.Permissions.IsWellFormed ||
            !string.Equals(native.Permissions.ProviderId, native.ProviderId, StringComparison.Ordinal) ||
            !IsConsentSatisfied(native.ProviderId, native.Permissions) ||
            (name is GetQueryResultsToolName or GetQueryDiagnosticsToolName &&
                (native.Permissions.DataSending?.MongoDocuments != true || native.Permissions.EnabledReadTools?.Contains(name, StringComparer.Ordinal) != true)) ||
            (name == GetWorkspaceContextToolName && native.Permissions.DataSending?.TabMetadata != true) ||
            (name == GetCachedSchemaToolName && (native.Permissions.EnabledReadTools?.Contains(name, StringComparer.Ordinal) != true ||
                native.Permissions.DataSending?.InferredSchema != true)) ||
            (name == GetWorkspaceContextToolName && native.Permissions.EnabledReadTools?.Contains(name, StringComparer.Ordinal) != true) ||
            (name == CreateWorkspaceFileToolName && (native.ProviderId is not (AgentProviderIds.GitHubCopilotSubscription or "local") ||
                !native.Permissions.NativeFileWrite || native.Permissions.Workspace?.UseFilesFolder != true ||
                native.Plan.Mode == AgentOperationMode.Planning ||
                (native.Plan.ConfirmationCategories & AgentConfirmationCategories.NativeFileWrite) == 0)) ||
            // The read behind read_file: only the local provider, and only with the send permission of workspace files
            // and the folder of the turn; the handler checks the active file's own permission when the path is that file.
            (name == ReadWorkspaceFileToolName && (native.ProviderId != "local" ||
                native.Permissions.DataSending?.WorkspaceFiles != true || native.Permissions.Workspace?.UseFilesFolder != true)) ||
            (name == ProposeFileEditToolName && (native.ConversationId == Guid.Empty ||
                native.Plan.ProposalHandling == AgentProposalHandling.Disabled || native.Plan.Mode == AgentOperationMode.Planning ||
                !(native.Permissions.EditProposals?.ActiveFile == true && native.Permissions.DataSending?.ActiveFile == true ||
                  native.Permissions.EditProposals?.OtherWorkspaceFiles == true && native.Permissions.DataSending?.WorkspaceFiles == true &&
                  native.Permissions.Workspace?.UseFilesFolder == true))))
            return false;

        scope = new AgentMcpSessionScope(Guid.Empty, Guid.Empty, native.ProviderId, native.ConversationId,
            native.Plan with { ProductTools = [name] }, native.Permissions,
            WorkspaceContext: native.WorkspaceContext)
        {
            ActiveFileAttachmentResolved = native.ActiveFileAttachmentResolved,
            ActiveFileAttachmentMatchesSnapshot = native.ActiveFileAttachmentMatchesSnapshot,
        };
        return true;
    }

    internal static bool NativeDestinationMatches(AgentOutputDestination destination, string providerId) =>
        providerId == "local"
            ? destination.Kind == AgentOutputDestinationKind.Local
            : destination.Kind == AgentOutputDestinationKind.ProviderExternal &&
              string.Equals(destination.ProviderId, providerId, StringComparison.Ordinal);

    /// <summary>
    /// Release gate of per-session tools that touch no MongoDB namespace: the channel is still current and the tool is
    /// still in the turn plan of its scope. There is no profile or grant to revalidate.
    /// </summary>
    internal async Task<AgentToolInvocationResult?> RevalidateSessionReleaseAsync(AgentPrincipal principal,
        AgentInvocationContext context, AgentOutputDestination destination, AgentOutputDataScope? outputScope,
        string name, CancellationToken cancellationToken)
    {
        if (principal.Origin == AgentPrincipalOrigin.External &&
            await execution.CheckPrincipalCurrentAsync(principal, cancellationToken).ConfigureAwait(false) is { } channelDenial)
            return channelDenial;
        return IsSessionCallBound(principal, context, destination, outputScope, name, out _)
            ? null
            : AgentToolInvocationResult.Failure(PermissionDenied, AgentAuditDecisionReason.PermissionMissing);
    }

    internal bool IsCurrentWorkspaceSnapshot(AgentPrincipal principal, AgentInvocationContext context,
        EsilvaSoft.KapibaraStudio.Core.Agents.AgentWorkspaceContext expected)
    {
        var current = principal.Origin == AgentPrincipalOrigin.External
            ? catalog.SessionScopeOf(principal)?.WorkspaceContext
            : principal.Origin == AgentPrincipalOrigin.Internal && context.SessionId is { } sessionId &&
              context.TurnId is { } turnId
                ? sessionTools?.NativeChatTurnScopes?.Find(sessionId, turnId)?.WorkspaceContext
                : null;
        // Snapshot instances are immutable and are passed from the UI capture into the exact turn scope. Reference
        // identity makes a workspace/tab replacement invalidate an in-flight response without comparing buffer text.
        return ReferenceEquals(current, expected);
    }
}
