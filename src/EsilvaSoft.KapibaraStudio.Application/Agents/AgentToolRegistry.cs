using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Default-deny internal executable tool registry.</summary>
public sealed class AgentToolRegistry : IAgentToolRegistry
{
    public const string ListConnectionsToolName = "list_connections";
    public const string ListDatabasesToolName = "list_databases";
    public const string ListCollectionsToolName = "list_collections";
    public const string GetCollectionSchemaToolName = "get_collection_schema";
    public const string MongoFindToolName = "mongo_find";
    public const string MongoCountToolName = "mongo_count";
    public const string SampleDocumentsToolName = "sample_documents";
    public const string MongoFindOneToolName = "mongo_find_one";
    public const string GetDocumentToolName = "get_document";
    public const string MongoDistinctToolName = "mongo_distinct";
    public const string GetIndexesToolName = "get_indexes";
    public const string GetSearchIndexesToolName = "get_search_indexes";
    public const string CreateWorkspaceFileToolName = "create_workspace_file";
    public const string GetQueryResultsToolName = "get_query_results";
    public const string GetQueryDiagnosticsToolName = "get_query_diagnostics";
    public const string MongoExplainToolName = "mongo_explain";

    /// <summary>Per-session tool: reads the autocomplete schema cache only; never samples the database.</summary>
    public const string GetCachedSchemaToolName = "get_cached_schema";

    /// <summary>Per-session tool: workspace folder, active file and the tab's connection › database › collection.</summary>
    public const string GetWorkspaceContextToolName = "get_workspace_context";

    /// <summary>Per-session tool: registers an edit proposal for review; never writes to disk.</summary>
    public const string ProposeFileEditToolName = "propose_file_edit";

    /// <summary>
    /// Reads one workspace text file for the local agent, redacted and by line window. Planned only for the local
    /// provider next to <c>propose_file_edit</c> with workspace-file permissions, and never announced: it is the
    /// runtime read behind <c>read_file</c> of the v2 catalog.
    /// </summary>
    public const string ReadWorkspaceFileToolName = "read_workspace_file";

    /// <summary>
    /// Per-session permission-prompt tool of the Claude Code CLI (<c>--permission-prompt-tool mcp__kapibarastudio__approve</c>).
    /// Answers only from a human decision; never "always".
    /// </summary>
    public const string ApproveToolName = "approve";

    // Historical identifiers only. No descriptor, schema, handler or release flag can execute them.
    public const string InsertOneToolName = "insert_one";
    public const string UpdateOneToolName = "update_one";
    public const string DeleteOneToolName = "delete_one";
    public const string CreateIndexToolName = "create_index";
    public const string DropIndexToolName = "drop_index";

    /// <summary>
    /// Concurrent calls admitted per invocation session. For MCP the session is the enrolled channel, so every proxy
    /// connection of one channel shares these slots; ingress limits above this value only produce <c>Busy</c>.
    /// </summary>
    public const int MaximumConcurrentCallsPerSession = AgentToolInvocationQuota.MaximumPerSession;
    internal const int MaximumCachedSchemaFields = 500;
    internal const int MaximumCachedSchemaDepth = 8;

    private const string DeadlineExceeded = "DeadlineExceeded";
    private const string Busy = "Busy";
    private const string ToolCallLimitExceeded = "ToolCallLimitExceeded";
    private static readonly TimeSpan DefaultExecutionTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaximumExecutionTimeout = TimeSpan.FromSeconds(30);
    private readonly IAgentAuditRepository _audit;
    private readonly AgentToolInvocationQuota _quota = new();
    private readonly TimeSpan _executionTimeout;
    private readonly AgentSessionToolPorts? _sessionTools;
    private readonly AgentToolCatalog _catalog;
    private readonly AgentToolExecution _execution;
    private readonly AgentToolSessionGate _session;
    private readonly AgentToolConfirmation _confirmation;
    private readonly AgentToolReadPolicy _readPolicy;
    private readonly AgentToolReadDispatcher _reads;

    public AgentToolRegistry(
        IConnectionProfileRepository profiles,
        IAgentAuthorizationPolicyProvider policies,
        IAgentPermissionEvaluator permissions,
        IAgentAuditRepository audit,
        TimeSpan? executionTimeout = null,
        IMongoMetadataSource? metadata = null,
        IAgentSchemaSamplingConsentProvider? schemaSamplingConsent = null,
        IAgentMongoFindSource? find = null,
        IAgentMongoCountSource? count = null,
        IAgentMongoDistinctSource? distinct = null,
        IAgentMongoIndexSource? indexes = null,
        IAgentMongoExplainSource? explain = null,
        AgentToolExposure? exposure = null,
        IAgentPrincipalAuthority? principalAuthority = null,
        IAgentMongoWriteSource? write = null,
        IAgentWriteApprovalAuthority? writeApprovals = null,
        AgentSessionToolPorts? sessionTools = null,
        AgentToolExposure? inProcessExposure = null,
        AgentToolExposure? copilotExposure = null,
        AgentToolExposure? claudeExposure = null,
        AgentToolExposure? localExposure = null)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(policies);
        ArgumentNullException.ThrowIfNull(permissions);
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        if (sessionTools is not null && (sessionTools.SessionScopes is null ||
            sessionTools.ApprovalTimeout <= TimeSpan.Zero ||
            sessionTools.ApprovalTimeout > AgentWriteApprovalCoordinator.DefaultApprovalTimeout))
            throw new ArgumentException("Portas das tools de sessão inválidas.", nameof(sessionTools));
        _sessionTools = sessionTools;
        var requestedTimeout = executionTimeout ?? DefaultExecutionTimeout;
        if (requestedTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(executionTimeout));
        _executionTimeout = requestedTimeout > MaximumExecutionTimeout ? MaximumExecutionTimeout : requestedTimeout;

        // Legacy source/approval parameters remain source-compatible for test and migration callers only.
        // They are deliberately neither stored nor executed; removed tool names have no catalog entry.
        _catalog = new AgentToolCatalog(metadata, indexes, principalAuthority, sessionTools, exposure,
            inProcessExposure, copilotExposure, claudeExposure, localExposure);
        _execution = new AgentToolExecution(principalAuthority);
        _session = new AgentToolSessionGate(_catalog, sessionTools, _execution);
        _confirmation = new AgentToolConfirmation(audit, sessionTools, _catalog, _execution);
        _readPolicy = new AgentToolReadPolicy(profiles, policies, permissions, _catalog, _session, _execution);
        _reads = new AgentToolReadDispatcher(profiles, _readPolicy, permissions, metadata, indexes, _executionTimeout,
            sessionTools, _catalog, _session, _execution);
    }

    public AgentToolExposureStage ExposureStage =>
        _catalog.ExposureStage;

    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() =>
        _catalog.GetDescriptors();

    public IReadOnlyList<AgentToolDescriptor> GetInProcessDescriptors(string providerId) =>
        _catalog.GetInProcessDescriptors(providerId);

    public IReadOnlyList<AgentToolDescriptor> GetChannelDescriptors() =>
        _catalog.GetChannelDescriptors();

    public IReadOnlyList<AgentToolDescriptor> GetSessionChannelDescriptors(string providerId) =>
        _catalog.GetSessionChannelDescriptors(providerId);

    public static bool IsSessionTool(string? name) =>
        AgentToolCatalog.IsSessionTool(name);

    public AgentToolDescriptor? FindDescriptor(string? name) =>
        _catalog.FindDescriptor(name);

    public string? GetSessionChannelInputSchemaJson(string providerId, string? name) =>
        _catalog.GetSessionChannelInputSchemaJson(providerId, name);

    public string? GetSessionChannelOutputSchemaJson(string providerId, string? name) =>
        _catalog.GetSessionChannelOutputSchemaJson(providerId, name);

    public AgentToolDescriptor? FindInProcessDescriptor(string providerId, string? name) =>
        _catalog.FindInProcessDescriptor(providerId, name);

    public string? GetInputSchemaJson(string? name) =>
        _catalog.GetInputSchemaJson(name);

    public string? GetInProcessInputSchemaJson(string providerId, string? name) =>
        _catalog.GetInProcessInputSchemaJson(providerId, name);

    public string? GetInProcessOutputSchemaJson(string providerId, string? name) =>
        _catalog.GetInProcessOutputSchemaJson(providerId, name);

    public string? GetOutputSchemaJson(string? name) =>
        _catalog.GetOutputSchemaJson(name);

    internal static string? CatalogInputSchemaJson(string? name) =>
        AgentToolCatalog.CatalogInputSchemaJson(name);

    public async Task<AgentToolInvocationResult> InvokeAsync(
        AgentPrincipal? principal,
        AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope,
        string? name,
        string? argumentsJson,
        CancellationToken cancellationToken = default)
    {
        // The principal is minted only by trusted runtime/broker code (internal constructor). Its origin must
        // match the channel that carried the call: an external MCP client is always an external recipient.
        if (principal is not null && invocationContext is not null && destination is not null &&
            !IsAuthenticatedChannelBinding(principal, invocationContext, destination))
            return AgentToolInvocationResult.Failure(PermissionDenied);
        // Per-session tools and the turn plan: a session-only tool, or any tool outside the plan of a per-session
        // channel, is indistinguishable from an unknown tool (no audit, policy, profile or source access).
        if (!_session.IsExposedToPrincipal(principal, name, invocationContext, destination, outputDataScope))
            return AgentToolInvocationResult.Failure(UnknownTool);
        var invocationDescriptor = _catalog.FindDescriptorForInvocation(principal, invocationContext, name);
        if (invocationDescriptor is null) return AgentToolInvocationResult.Failure(UnknownTool);
        // The confirmation waits for a human (up to the approval window), dispatches nothing and releases no data: it
        // has its own path, outside the 30 s execution deadline, the audit ledger and the per-turn budget.
        if (name == ApproveToolName)
            return await _confirmation.InvokeApproveAsync(principal, invocationContext, destination, argumentsJson, cancellationToken)
                .ConfigureAwait(false);
        var confirmationFailure = await _confirmation.ConfirmInternalProductToolAsync(principal, invocationContext, destination,
            name, argumentsJson, cancellationToken).ConfigureAwait(false);
        if (confirmationFailure is not null) return confirmationFailure;
        var missingConfirmation = _confirmation.ConsumeRequiredConfirmation(principal, name, argumentsJson);
        if (missingConfirmation is not null) return missingConfirmation;
        if (name == CreateWorkspaceFileToolName)
            return await InvokeCreateWorkspaceFileAuditedAsync(principal!, invocationContext!, destination!,
                outputDataScope, argumentsJson, cancellationToken).ConfigureAwait(false);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_executionTimeout);
        // Only a trusted principal and a complete invocation can identify an auditable operation.
        // Keep the registry private until an authenticated ingress constructs both objects.
        var auditable = principal is not null && IsCompleteInvocationContext(invocationContext) &&
            destination is not null && IsValidDestination(destination, invocationContext!) &&
            invocationDescriptor is not null;
        AgentAuditEvent? intent = null;
        var intentWritten = false;
        var terminalWritten = false;
        var successfulReadAudited = false;
        try
        {
            deadline.Token.ThrowIfCancellationRequested();
            if (auditable)
            {
                intent = CreateAuditIntent(principal!, invocationContext!, destination!, name!, argumentsJson);
                try
                {
                    await _execution.AwaitWithCancellationAsync(_audit.AppendAsync(intent, deadline.Token), deadline.Token)
                        .ConfigureAwait(false);
                    intentWritten = true;
                }
                catch (OperationCanceledException) when (deadline.Token.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    return AgentToolInvocationResult.Failure(PermissionDenied);
                }
            }

            // The intent is durable before admission. A rejected call is still counted for its
            // turn and receives a correlated, typed audit outcome without touching a source.
            // External (MCP) calls have no model turn: they share the session (= enrolled channel) and global
            // concurrency slots but no per-turn budget. Saturated slots answer Busy (retryable); an exhausted
            // turn budget answers ToolCallLimitExceeded. Both are audited as Denied/LimitExceeded.
            var quotaBusy = false;
            var nativeQuotaScope = auditable && principal!.Origin == AgentPrincipalOrigin.Internal
                ? _sessionTools?.NativeChatTurnScopes?.Find(invocationContext!.SessionId!.Value, invocationContext.TurnId!.Value)
                : null;
            // Use the permission snapshot of this exact in-process turn, never current persisted settings or model arguments.
            int? maximumCalls = nativeQuotaScope is not null &&
                (nativeQuotaScope.ProviderId is AgentProviderIds.GitHubCopilotSubscription or "local") &&
                nativeQuotaScope.ProviderId == invocationContext!.ProviderId && nativeQuotaScope.Permissions.IsWellFormed
                ? nativeQuotaScope.Permissions.MaximumToolCallsPerTurn : AgentToolInvocationQuota.LegacyMaximumPerTurn;
            using var quotaLease = auditable
                ? _quota.TryEnter(invocationContext!.SessionId!.Value, invocationContext.TurnId!.Value,
                    intent!.ConnectionId, trackTurn: principal!.Origin != AgentPrincipalOrigin.External,
                    out quotaBusy, maximumCalls)
                : null;
            var result = auditable && quotaLease is null
                ? AgentToolInvocationResult.Failure(quotaBusy ? Busy : ToolCallLimitExceeded,
                    AgentAuditDecisionReason.LimitExceeded)
                : auditable && await _execution.CheckPrincipalCurrentAsync(principal!, deadline.Token).ConfigureAwait(false) is
                    { } channelDenial
                    ? channelDenial
                    : await InvokeWithQuotaLeaseAsync(quotaLease, principal, invocationContext, destination,
                        outputDataScope, name, argumentsJson, deadline.Token).ConfigureAwait(false);
            deadline.Token.ThrowIfCancellationRequested();
            if (result.Succeeded)
                result = await _readPolicy.RevalidateReleaseAsync(result, principal!, invocationContext!, destination!,
                    outputDataScope, name!, argumentsJson, deadline.Token).ConfigureAwait(false) ?? result;
            if (intentWritten && !await AppendOutcomeAsync(intent!, result).ConfigureAwait(false))
                return AgentToolInvocationResult.Failure(PermissionDenied);
            terminalWritten = intentWritten;
            successfulReadAudited = terminalWritten && result.Succeeded;
            if (result.Succeeded)
            {
                // Audit persistence can block. A result read before a revocation must not escape
                // merely because its terminal audit was already written.
                var lateDenial = await _readPolicy.RevalidateReleaseAsync(result, principal!, invocationContext!, destination!,
                    outputDataScope, name!, argumentsJson, deadline.Token).ConfigureAwait(false);
                if (lateDenial is not null)
                {
                    if (!await AppendLateSuppressionAsync(intent!, lateDenial).ConfigureAwait(false))
                        return AgentToolInvocationResult.Failure(PermissionDenied);
                    return lateDenial;
                }
            }
            deadline.Token.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            if (successfulReadAudited && !await AppendLateSuppressionAsync(intent!,
                    AgentToolInvocationResult.Failure(DeadlineExceeded)).ConfigureAwait(false))
                return AgentToolInvocationResult.Failure(PermissionDenied);
            if (intentWritten && !terminalWritten && !await AppendOutcomeAsync(intent!,
                    AgentToolInvocationResult.Failure(DeadlineExceeded)).ConfigureAwait(false))
                return AgentToolInvocationResult.Failure(PermissionDenied);
            return AgentToolInvocationResult.Failure(DeadlineExceeded);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (successfulReadAudited)
                await AppendLateSuppressionAsync(intent!, null).ConfigureAwait(false);
            else if (intentWritten && !terminalWritten)
                await AppendOutcomeAsync(intent!, null).ConfigureAwait(false);
            throw;
        }
        catch
        {
            if (successfulReadAudited)
                await AppendLateSuppressionAsync(intent!, AgentToolInvocationResult.Failure("ExecutionFailed"))
                    .ConfigureAwait(false);
            else if (intentWritten && !terminalWritten)
                await AppendOutcomeAsync(intent!, AgentToolInvocationResult.Failure("ExecutionFailed"))
                    .ConfigureAwait(false);
            return AgentToolInvocationResult.Failure(PermissionDenied);
        }
    }

    // Before dispatch and before publication: the authenticated channel is still enrolled and the policy revision
    // captured when the principal was issued is still current. Unavailable authority denies.

    private async Task<AgentToolInvocationResult> InvokeWithQuotaLeaseAsync(
        AgentToolInvocationLease? lease, AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken)
    {
        var previous = _execution.ActiveLease;
        _execution.ActiveLease = lease;
        try
        {
            return await _reads.DispatchAsync(principal, invocationContext, destination, outputDataScope,
                name, argumentsJson, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _execution.ActiveLease = previous;
        }
    }

    private static AgentAuditEvent CreateAuditIntent(
        AgentPrincipal principal, AgentInvocationContext context, AgentOutputDestination destination,
        string name, string? argumentsJson)
    {
        var startedAt = DateTimeOffset.UtcNow;
        Guid connectionId;
        string? database;
        bool parsed;
        if (name is GetIndexesToolName or GetSearchIndexesToolName or GetCachedSchemaToolName)
            parsed = AgentToolReadDispatcher.TryParseGetIndexesArguments(argumentsJson, out connectionId, out database, out _);
        else if (IsSessionTool(name))
        {
            parsed = false;
            connectionId = Guid.Empty;
            database = null;
        }
        else
            parsed = AgentToolReadDispatcher.TryParseMetadataArguments(name, argumentsJson, out connectionId, out database, out _);
        var permission = name switch
        {
            GetCachedSchemaToolName => AgentPermission.ReadSchema,
            GetQueryResultsToolName => AgentPermission.ReadDocuments,
            GetQueryDiagnosticsToolName => AgentPermission.ReadDiagnostics,
            _ => AgentPermission.ReadMetadata
        };
        return new AgentAuditEvent(Guid.NewGuid(), AgentAuditEvent.CurrentSchemaVersion, startedAt,
            principal.Id, Guid.NewGuid(), context.SessionId, context.TurnId,
            AuditChannelOf(destination),
            destination.ProviderId,
            name, 1, AgentToolRisk.ReadOnly, permission,
            AgentAuditDecision.Requested, AgentAuditOutcome.Intent, principal.PolicyRevision,
            parsed && connectionId != Guid.Empty ? connectionId : null, 0, 0, 0)
        {
            NamespaceKind = database is null ? AgentAuditNamespaceKind.None : AgentAuditNamespaceKind.Pseudonym,
            NamespacePseudonym = database is null ? null : Guid.NewGuid().ToString("N"),
            DecisionReason = AgentAuditDecisionReason.NotEvaluated,
            ApprovalState = AgentAuditApprovalState.NotRequired,
            StartedAtUtc = startedAt
        }.Validate();
    }

    private async Task<bool> AppendOutcomeAsync(AgentAuditEvent intent, AgentToolInvocationResult? result)
    {
        var succeeded = result?.Succeeded == true;
        var cancelled = result is null || result.ErrorCode == DeadlineExceeded;
        // Quota refusals dispatch nothing and remain Denied/LimitExceeded, distinct from missing permission.
        var denied = result?.ErrorCode is PermissionDenied or InvalidArguments or UnknownTool or Busy or ToolCallLimitExceeded or
            AgentToolConfirmation.ConfirmationRejected or AgentToolConfirmation.ConfirmationExpired;
        var reason = succeeded ? AgentAuditDecisionReason.PolicyAllowed : cancelled ? AgentAuditDecisionReason.Cancelled :
            result?.AuditReason is { } auditReason ? auditReason :
            result?.ErrorCode == InvalidArguments ? AgentAuditDecisionReason.ValidationRejected :
            result?.ErrorCode == ResultTooLarge ? AgentAuditDecisionReason.LimitExceeded :
            denied ? AgentAuditDecisionReason.PermissionMissing : AgentAuditDecisionReason.ExecutionFailed;
        var outcome = succeeded ? AgentAuditOutcome.Succeeded : cancelled ? AgentAuditOutcome.Cancelled :
            reason == AgentAuditDecisionReason.ExecutionFailed ? AgentAuditOutcome.Failed :
            denied ? AgentAuditOutcome.Denied : AgentAuditOutcome.Failed;
        try
        {
            var completedAt = DateTimeOffset.UtcNow;
            var elapsed = completedAt - intent.StartedAtUtc;
            // An unrepresentable duration leaves a visible unresolved intent and suppresses output.
            if (elapsed < TimeSpan.Zero || elapsed > TimeSpan.FromMilliseconds(AgentAuditEvent.MaximumDurationMilliseconds))
                return false;
            var duration = (elapsed.Ticks + TimeSpan.TicksPerMillisecond - 1) /
                TimeSpan.TicksPerMillisecond;
            var itemCount = 0;
            var outputBytes = 0;
            if (succeeded && result?.StructuredContentJson is { } json)
            {
                outputBytes = Encoding.UTF8.GetByteCount(json);
                using var document = JsonDocument.Parse(json);
                itemCount = intent.ToolName is GetQueryDiagnosticsToolName or GetWorkspaceContextToolName or ProposeFileEditToolName or ReadWorkspaceFileToolName ? 1 :
                    document.RootElement.GetProperty(intent.ToolName switch
                    {
                        ListConnectionsToolName => "connections",
                        GetCachedSchemaToolName => "fields",
                        GetQueryResultsToolName => "results",
                        GetIndexesToolName or GetSearchIndexesToolName => "indexes",
                        _ => "names"
                    }).GetArrayLength();
            }
            var terminal = intent with
            {
                Id = Guid.NewGuid(),
                OccurredAtUtc = completedAt,
                Decision = succeeded ? AgentAuditDecision.Allowed : AgentAuditDecision.Denied,
                Outcome = outcome,
                DurationMilliseconds = duration,
                ItemCount = itemCount,
                OutputBytes = outputBytes,
                DecisionReason = reason,
                CompletedAtUtc = completedAt
            };
            using var appendDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await _execution.AwaitWithCancellationAsync(_audit.AppendAsync(terminal, appendDeadline.Token), appendDeadline.Token)
                .ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private Task<bool> AppendLateSuppressionAsync(AgentAuditEvent intent, AgentToolInvocationResult? result)
    {
        // The durable ledger allows one terminal per invocation. A second, terminal-only read
        // event records that output was withheld after execution was already audited. It carries
        // no result bytes and never implies the MongoDB read was rolled back.
        var suppression = intent with { InvocationId = Guid.NewGuid() };
        return AppendOutcomeAsync(suppression, result);
    }

    private static bool IsAuthenticatedChannelBinding(
        AgentPrincipal principal, AgentInvocationContext context, AgentOutputDestination destination) =>
        principal.Origin switch
        {
            // The runtime (internal) never reaches the MCP channel; an authenticated MCP client (external) only
            // ever receives McpExternal, so its audit channel cannot be confused with a chat provider.
            AgentPrincipalOrigin.Internal => context.ClientId is null &&
                destination.Kind != AgentOutputDestinationKind.McpExternal,
            AgentPrincipalOrigin.External => context.ClientId is { } clientId && clientId != Guid.Empty &&
                destination.Kind == AgentOutputDestinationKind.McpExternal,
            _ => false
        };

    /// <summary>The audit channel is derived from the typed destination, never from a provider or client name.</summary>
    internal static AgentAuditChannel AuditChannelOf(AgentOutputDestination destination) => destination.Kind switch
    {
        AgentOutputDestinationKind.Local => AgentAuditChannel.Internal,
        AgentOutputDestinationKind.McpExternal => AgentAuditChannel.McpExternal,
        _ => AgentAuditChannel.ProviderExternal
    };

    private async Task<AgentToolInvocationResult> InvokeCreateWorkspaceFileAuditedAsync(AgentPrincipal principal,
        AgentInvocationContext context, AgentOutputDestination destination, AgentOutputDataScope? outputScope,
        string? argumentsJson, CancellationToken cancellationToken)
    {
        if (!TryParseCreateFile(argumentsJson, out var path, out var content))
            return AgentToolInvocationResult.Failure(InvalidArguments);
        if (!_session.IsSessionCallBound(principal, context, destination, outputScope, CreateWorkspaceFileToolName, out var scope) ||
            !CanCreate(scope) || scope.WorkspaceContext is not { } snapshot || _sessionTools?.FileCreator is not { } creator)
            return AgentToolInvocationResult.Failure(PermissionDenied);
        var exclusions = scope.Permissions!.Workspace.EffectiveExclusions.ToArray();
        if (!AgentWorkspacePaths.TryResolveInside(snapshot.WorkspaceFolder, path, exclusions, out _, out var relative,
                out var pathError, _sessionTools.PathProbe))
            return AgentToolFileProposal.Refuse(AgentToolFileProposal.MapProposalPathError(pathError));
        var native = _sessionTools.NativeChatTurnScopes?.Find(context.SessionId!.Value, context.TurnId!.Value);
        var intent = (CreateAuditIntent(principal, context, destination, CreateWorkspaceFileToolName, argumentsJson) with
        {
            Risk = AgentToolRisk.Write, Permission = AgentPermission.CreateWorkspaceFiles, ApprovalState = AgentAuditApprovalState.Pending,
            ApprovalId = Guid.NewGuid()
        }).Validate();
        if (!await _confirmation.TryAppendAuditAsync(intent).ConfigureAwait(false)) return AgentToolInvocationResult.Failure(PermissionDenied);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_executionTimeout);
        using var lease = _quota.TryEnter(context.SessionId!.Value, context.TurnId!.Value, null,
            trackTurn: principal.Origin != AgentPrincipalOrigin.External, out var busy,
            native is not null ? native.Permissions.MaximumToolCallsPerTurn : AgentToolInvocationQuota.LegacyMaximumPerTurn);
        var created = false;
        AgentToolInvocationResult result;
        try
        {
            if (lease is null) result = AgentToolInvocationResult.Failure(busy ? Busy : ToolCallLimitExceeded);
            else if (!await AuthorizeCommit(deadline.Token).ConfigureAwait(false)) result = AgentToolInvocationResult.Failure(PermissionDenied);
            else
            {
                // Await actual completion. A timeout never detaches a task that may publish a file later.
                var status = await creator.CreateAsync(snapshot.WorkspaceFolder!, relative, content!, exclusions,
                    AuthorizeCommit, deadline.Token).ConfigureAwait(false);
                created = status == AgentFileCreationStatus.Created;
                result = created ? AgentToolInvocationResult.Success(JsonSerializer.Serialize(new
                {
                    status = "created", path = relative, bytes = Encoding.UTF8.GetByteCount(content!)
                }, SerializerOptions)) : AgentToolInvocationResult.Failure(status switch
                {
                    AgentFileCreationStatus.AlreadyExists => "FileAlreadyExists",
                    AgentFileCreationStatus.ParentMissing => "ParentDirectoryNotFound",
                    AgentFileCreationStatus.PermissionDenied => PermissionDenied,
                    AgentFileCreationStatus.PathRejected => "InvalidPath",
                    _ => "FileCreationFailed"
                });
            }
        }
        catch (OperationCanceledException) { result = AgentToolInvocationResult.Failure("FileCreationCancelled"); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { result = AgentToolInvocationResult.Failure("FileCreationFailed"); }
        var terminal = AgentToolConfirmation.ConfirmationTerminal(intent, AgentToolConfirmationDecision.ApprovedOnce, expired: false);
        if (terminal is null) return AgentToolInvocationResult.Failure(created ? "FileCreatedAuditIncomplete" : PermissionDenied);
        terminal = terminal with
        {
            Outcome = created ? AgentAuditOutcome.Succeeded : AgentAuditOutcome.Failed,
            DecisionReason = created ? AgentAuditDecisionReason.ApprovalGranted : AgentAuditDecisionReason.ExecutionFailed,
            ItemCount = created ? 1 : 0,
            OutputBytes = result.StructuredContentJson is { } json ? Encoding.UTF8.GetByteCount(json) : 0
        };
        if (!created && result.ErrorCode is PermissionDenied or Busy or ToolCallLimitExceeded or "FileAlreadyExists" or "ParentDirectoryNotFound" or "InvalidPath")
            terminal = terminal with
            {
                Outcome = AgentAuditOutcome.Denied, Decision = AgentAuditDecision.Denied,
                DecisionReason = result.ErrorCode is Busy or ToolCallLimitExceeded ? AgentAuditDecisionReason.LimitExceeded :
                    result.ErrorCode == PermissionDenied ? AgentAuditDecisionReason.PermissionMissing : AgentAuditDecisionReason.ValidationRejected
            };
        if (result.ErrorCode == "FileCreationCancelled")
            terminal = terminal with { Outcome = AgentAuditOutcome.Cancelled, DecisionReason = AgentAuditDecisionReason.Cancelled };
        if (!await _confirmation.TryAppendAuditAsync(terminal).ConfigureAwait(false))
            return AgentToolInvocationResult.Failure(created ? "FileCreatedAuditIncomplete" : PermissionDenied);
        return result;

        async Task<bool> AuthorizeCommit(CancellationToken token) =>
            await _execution.CheckPrincipalCurrentAsync(principal, token).ConfigureAwait(false) is null &&
            await _session.RevalidateSessionReleaseAsync(principal, context, destination, outputScope, CreateWorkspaceFileToolName, token)
                .ConfigureAwait(false) is null && _session.IsCurrentWorkspaceSnapshot(principal, context, snapshot) &&
            _session.IsSessionCallBound(principal, context, destination, outputScope, CreateWorkspaceFileToolName, out var current) &&
            CanCreate(current) &&
            current.Permissions!.Workspace.EffectiveExclusions.SequenceEqual(exclusions, StringComparer.Ordinal) &&
            (principal.Origin != AgentPrincipalOrigin.External || current.Generation == scope.Generation) &&
            (principal.Origin != AgentPrincipalOrigin.Internal ||
                ReferenceEquals(_sessionTools.NativeChatTurnScopes?.Find(context.SessionId!.Value, context.TurnId!.Value), native));
    }

    private static bool CanCreate(AgentMcpSessionScope scope) => scope.Permissions is { IsWellFormed: true, NativeFileWrite: true, Workspace.UseFilesFolder: true } permissions &&
        IsConsentSatisfied(scope.ProviderId, permissions) &&
        scope.Permissions.Workspace.EffectiveExclusions.All(AgentWorkspaceExclusions.IsValidPattern) &&
        scope.ProviderId is AgentProviderIds.GitHubCopilotSubscription or AgentProviderIds.ClaudeCodeSubscription or "local" &&
        scope.Plan is { Mode: not AgentOperationMode.Planning } plan &&
        (plan.ConfirmationCategories & AgentConfirmationCategories.NativeFileWrite) != 0;

    private static bool TryParseCreateFile(string? json, out string? path, out string? content)
    {
        path = null; content = null;
        if (json is null || Utf8ByteCount(json) > MaximumInputBytes) return false;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 4 });
            if (document.RootElement.ValueKind != JsonValueKind.Object) return false;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in document.RootElement.EnumerateObject())
            {
                if (!seen.Add(item.Name) || item.Value.ValueKind != JsonValueKind.String) return false;
                if (item.Name == "path") path = item.Value.GetString();
                else if (item.Name == "content") content = item.Value.GetString();
                else return false;
            }
            return path is { Length: > 0 and <= 1024 } && !Path.IsPathRooted(path) && !AgentWorkspacePaths.HasUnsafeSegment(path) &&
                content is { Length: <= 65536 } && !content.Contains('\0') &&
                new UTF8Encoding(false, true).GetByteCount(content) <= AgentToolFileProposal.MaximumProposalTextBytes;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException) { return false; }
    }
}
