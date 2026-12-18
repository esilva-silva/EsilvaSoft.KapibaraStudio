using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolValidation;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentToolCatalog
{
    private const string ListConnectionsInputSchema = """
        {"type":"object","properties":{},"additionalProperties":false}
        """;

    private const string ListConnectionsOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["connections","truncated"],"properties":{"connections":{"type":"array","items":{"type":"object","additionalProperties":false,"required":["id","name","readOnly"],"properties":{"id":{"type":"string","format":"uuid"},"name":{"type":"string"},"readOnly":{"type":"boolean"}}}},"truncated":{"type":"boolean"}}}
        """;

    private const string ListDatabasesInputSchema = """
        {"type":"object","additionalProperties":false,"required":["connectionId"],"properties":{"connectionId":{"type":"string","format":"uuid"},"skip":{"type":"integer","minimum":0,"maximum":10000}}}
        """;
    private const string ListCollectionsInputSchema = """
        {"type":"object","additionalProperties":false,"required":["connectionId","database"],"properties":{"connectionId":{"type":"string","format":"uuid"},"database":{"type":"string","minLength":1,"maxLength":255},"skip":{"type":"integer","minimum":0,"maximum":10000}}}
        """;
    private const string NamesOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["names","truncated"],"properties":{"names":{"type":"array","maxItems":200,"items":{"type":"string"}},"truncated":{"type":"boolean"}}}
        """;
    private const string GetIndexesInputSchema = """
        {"type":"object","additionalProperties":false,"required":["connectionId","database","collection"],"properties":{"connectionId":{"type":"string","format":"uuid"},"database":{"type":"string","minLength":1,"maxLength":255},"collection":{"type":"string","minLength":1,"maxLength":255}}}
        """;
    // v2 (ADR-056): adds the direction/kind of each key field, the TTL and the field paths referenced by a partial
    // filter. Filter values never leave the index source.
    private const string GetIndexesOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["indexes","truncated"],"properties":{"indexes":{"type":"array","maxItems":200,"items":{"type":"object","additionalProperties":false,"required":["name","keyFields","unique","sparse","hidden"],"properties":{"name":{"type":"string"},"keyFields":{"type":"array","items":{"type":"string"}},"keyDirections":{"type":"array","items":{"type":"string"}},"unique":{"type":"boolean"},"sparse":{"type":"boolean"},"hidden":{"type":"boolean"},"ttlSeconds":{"type":"integer","minimum":0},"partialFilterFields":{"type":"array","maxItems":32,"items":{"type":"string"}}}}},"truncated":{"type":"boolean"},"truncationReason":{"type":"string","const":"OutputLimit"}}}
        """;

    private const string GetSearchIndexesOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["indexes","truncated"],"properties":{"indexes":{"type":"array","maxItems":200,"items":{"type":"object","additionalProperties":false,"required":["name","type","status","queryable","fieldPaths"],"properties":{"name":{"type":"string"},"type":{"type":"string"},"status":{"type":"string"},"queryable":{"type":"boolean"},"fieldPaths":{"type":"array","maxItems":200,"items":{"type":"string"}}}}},"truncated":{"type":"boolean"}}}
        """;

    private const string GetCachedSchemaOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["available","source","fields","truncated"],"properties":{"available":{"type":"boolean"},"source":{"type":"string","enum":["sampled","learned","none"]},"reason":{"type":"string","enum":["NoCachedSchema","LearnedSchemaUnavailable"]},"observedAt":{"type":"string","format":"date-time"},"freshness":{"type":"string","enum":["fresh","stale"]},"sampleSize":{"type":"integer","minimum":0},"fields":{"type":"array","maxItems":500,"items":{"type":"object","additionalProperties":false,"required":["path","types","primaryType"],"properties":{"path":{"type":"string"},"types":{"type":"array","maxItems":16,"items":{"type":"object","additionalProperties":false,"required":["type","count"],"properties":{"type":{"type":"string"},"count":{"type":"integer","minimum":0}}}},"primaryType":{"type":"string"},"occurrence":{"type":"number","minimum":0,"maximum":1}}}},"truncated":{"type":"boolean"}}}
        """;

    private const string CreateWorkspaceFileInputSchema = """
        {"type":"object","additionalProperties":false,"required":["path","content"],"properties":{"path":{"type":"string","minLength":1,"maxLength":1024},"content":{"type":"string","maxLength":65536}}}
        """;
    private const string CreateWorkspaceFileOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["status","path","bytes"],"properties":{"status":{"type":"string","const":"created"},"path":{"type":"string"},"bytes":{"type":"integer","minimum":0}}}
        """;

    private const string GetQueryResultsInputSchema = """
        {"type":"object","additionalProperties":false,"properties":{"resultIndex":{"type":"integer","minimum":0,"maximum":9999,"default":0},"skip":{"type":"integer","minimum":0,"maximum":100000,"default":0},"limit":{"type":"integer","minimum":1,"maximum":100,"default":20}}}
        """;
    private const string GetQueryResultsOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["available","executionId","tabId","resultIndex","resultSetCount","results","hasMore","truncated","sourceTruncated"],"properties":{"available":{"type":"boolean"},"executionId":{"type":["string","null"]},"tabId":{"type":["string","null"]},"resultIndex":{"type":"integer"},"resultSetCount":{"type":"integer"},"results":{"type":"array","maxItems":100,"items":{"type":"string"}},"hasMore":{"type":"boolean"},"truncated":{"type":"boolean"},"sourceTruncated":{"type":"boolean"}}}
        """;
    private const string GetQueryDiagnosticsOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["available","executionId","tabId","status","errorCode","messages","errors","durationMs","truncated"],"properties":{"available":{"type":"boolean"},"executionId":{"type":["string","null"]},"tabId":{"type":["string","null"]},"status":{"type":["string","null"]},"errorCode":{"type":["string","null"]},"messages":{"type":"string"},"errors":{"type":"string"},"durationMs":{"type":"number"},"truncated":{"type":"boolean"}}}
        """;

    private const string GetWorkspaceContextOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["workspaceFolder","activeFile","tab"],"properties":{"workspaceFolder":{"type":["string","null"],"maxLength":1024},"activeFile":{"type":["object","null"],"additionalProperties":false,"required":["name","relativePath","insideWorkspace","excluded"],"properties":{"name":{"type":["string","null"],"maxLength":255},"relativePath":{"type":["string","null"],"maxLength":1024},"insideWorkspace":{"type":"boolean"},"excluded":{"type":"boolean"}}},"tab":{"type":["object","null"],"additionalProperties":false,"required":["connectionInScope"],"properties":{"connectionId":{"type":"string","format":"uuid"},"connectionName":{"type":"string","maxLength":255},"database":{"type":"string","maxLength":255},"collection":{"type":"string","maxLength":255},"connectionInScope":{"type":"boolean"}}}}}
        """;

    private const string ProposeFileEditInputSchema = """
        {"type":"object","additionalProperties":false,"properties":{"target":{"type":"string","const":"active_buffer"},"path":{"type":"string","minLength":1,"maxLength":1024},"edits":{"type":"array","minItems":1,"maxItems":50,"items":{"type":"object","additionalProperties":false,"required":["old_text","new_text"],"properties":{"old_text":{"type":"string","minLength":1,"maxLength":65536},"new_text":{"type":"string","maxLength":65536}}}},"new_content":{"type":"string","maxLength":65536}},"oneOf":[{"required":["path"],"not":{"required":["target"]}},{"required":["target"],"properties":{"target":{"const":"active_buffer"}},"not":{"required":["path"]}}],"allOf":[{"oneOf":[{"required":["edits"]},{"required":["new_content"]}]}]}
        """;

    private const string ReadWorkspaceFileInputSchema = """
        {"type":"object","additionalProperties":false,"required":["path"],"properties":{"path":{"type":"string","minLength":1,"maxLength":1024},"startLine":{"type":"integer","minimum":1,"maximum":1000000},"lines":{"type":"integer","minimum":1,"maximum":2000}}}
        """;

    private const string ReadWorkspaceFileOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["path","startLine","lines","totalLines","active"],"properties":{"path":{"type":"string"},"startLine":{"type":"integer","minimum":1},"lines":{"type":"array","items":{"type":"string"}},"totalLines":{"type":"integer","minimum":0},"active":{"type":"boolean"}}}
        """;

    private const string ProposeFileEditOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["status","proposalId","added","removed","hunks"],"properties":{"status":{"type":"string","const":"registered"},"proposalId":{"type":"string","format":"uuid"},"added":{"type":"integer","minimum":0},"removed":{"type":"integer","minimum":0},"hunks":{"type":"integer","minimum":1}}}
        """;

    private const string ApproveInputSchema = """
        {"type":"object","additionalProperties":false,"required":["tool_name","input"],"properties":{"tool_name":{"type":"string","minLength":1,"maxLength":256},"input":{"type":"object"},"tool_use_id":{"type":"string","maxLength":256}}}
        """;

    private const string ApproveOutputSchema = """
        {"type":"object","additionalProperties":false,"required":["behavior"],"properties":{"behavior":{"type":"string","enum":["allow","deny"]},"updatedInput":{"type":"object"},"message":{"type":"string","maxLength":512}}}
        """;

    private static readonly ReadOnlyCollection<AgentToolDescriptor> Descriptors = Array.AsReadOnly(
        [new AgentToolDescriptor(ListConnectionsToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
         new AgentToolDescriptor(ListDatabasesToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
         new AgentToolDescriptor(ListCollectionsToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
         new AgentToolDescriptor(GetIndexesToolName, 2, AgentToolRisk.ReadOnly,
             [AgentPermission.ReadMetadata]),
         // Per-session tools (ADR-056): exposed only to the principal of a per-session channel and only when its turn
         // plan names them. None of them writes to MongoDB or to disk, so they are ReadOnly for the MongoDB risk model.
         // The workspace/proposal/confirmation tools touch no namespace; ReadMetadata is their audit classification.
         new AgentToolDescriptor(GetCachedSchemaToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadSchema]),
         new AgentToolDescriptor(GetWorkspaceContextToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
         new AgentToolDescriptor(ProposeFileEditToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
         new AgentToolDescriptor(ReadWorkspaceFileToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
         new AgentToolDescriptor(ApproveToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
         new AgentToolDescriptor(CreateWorkspaceFileToolName, 1, AgentToolRisk.Write, [AgentPermission.CreateWorkspaceFiles]),
         new AgentToolDescriptor(GetQueryResultsToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadDocuments]),
         new AgentToolDescriptor(GetQueryDiagnosticsToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadDiagnostics, AgentPermission.ReadDocuments]),
         new AgentToolDescriptor(GetSearchIndexesToolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata])]);

    private readonly IMongoMetadataSource? _metadata;
    private readonly IAgentMongoIndexSource? _indexes;
    private readonly AgentToolExposure _exposure;
    private readonly IAgentPrincipalAuthority? _principalAuthority;
    private readonly AgentSessionToolPorts? _sessionTools;
    private readonly AgentToolExposure _inProcessExposure;
    private readonly AgentToolExposure _copilotExposure;
    private readonly AgentToolExposure _localExposure;
    private readonly AgentToolExposure _claudeExposure;

    internal AgentToolCatalog(IMongoMetadataSource? metadata, IAgentMongoIndexSource? indexes,
        IAgentPrincipalAuthority? principalAuthority, AgentSessionToolPorts? sessionTools,
        AgentToolExposure? exposure, AgentToolExposure? inProcessExposure, AgentToolExposure? copilotExposure,
        AgentToolExposure? claudeExposure, AgentToolExposure? localExposure)
    {
        _metadata = metadata;
        _indexes = indexes;
        // Closed by default: a registry exposes nothing until its composition names an approved stage.
        _exposure = exposure ?? AgentToolExposure.None;
        _principalAuthority = principalAuthority;
        _sessionTools = sessionTools;
        // In-process providers announce only what this (narrower) gate releases; omitted = the registry exposure.
        _inProcessExposure = inProcessExposure ?? _exposure;
        _copilotExposure = copilotExposure ?? _inProcessExposure;
        // The on-device agent has its own gate so opening it never grants tools to other in-process providers.
        _localExposure = localExposure ?? _inProcessExposure;
        _claudeExposure = claudeExposure ?? _exposure;
    }

    /// <summary>Stage released for this instance. Unreleased tools behave as unknown tools.</summary>
    internal AgentToolExposureStage ExposureStage => _exposure.Stage;

    /// <summary>
    /// Tools announced to in-process providers. Provider-only tools such as <c>approve</c> remain excluded.
    /// </summary>
    internal IReadOnlyList<AgentToolDescriptor> GetDescriptors() =>
        Descriptors.Where(descriptor => IsAvailable(descriptor.Name) && !IsSessionTool(descriptor.Name) &&
            _inProcessExposure.Exposes(descriptor.Name) && _exposure.Exposes(descriptor.Name)).ToArray();

    /// <summary>Provider-specific catalog for trusted in-process native chat; never used by MCP discovery.</summary>
    internal IReadOnlyList<AgentToolDescriptor> GetInProcessDescriptors(string providerId) =>
        InProcessExposureFor(providerId) is { } exposure
            ? Descriptors.Where(descriptor => descriptor.Name != ApproveToolName && IsProductInProcessTool(descriptor.Name) &&
                IsAvailable(descriptor.Name, exposure)).ToArray()
            : [];

    /// <summary>
    /// Tools from the shared release stage for the MCP broker. Provider-scoped session tools are obtained through
    /// <see cref="GetSessionChannelDescriptors"/> so they do not expand unscoped/external MCP discovery.
    /// </summary>
    internal IReadOnlyList<AgentToolDescriptor> GetChannelDescriptors() =>
        Descriptors.Where(descriptor => IsAvailable(descriptor.Name)).ToArray();

    internal IReadOnlyList<AgentToolDescriptor> GetSessionChannelDescriptors(string providerId) =>
        string.Equals(providerId, AgentProviderIds.ClaudeCodeSubscription, StringComparison.Ordinal)
            ? Descriptors.Where(descriptor => IsAvailable(descriptor.Name) || IsAvailable(descriptor.Name, _claudeExposure)).ToArray()
            : GetChannelDescriptors();

    /// <summary>Tools that exist only for the principal of a per-session channel.</summary>
    internal static bool IsSessionTool(string? name) =>
        name is CreateWorkspaceFileToolName or GetCachedSchemaToolName or GetWorkspaceContextToolName or ProposeFileEditToolName or ApproveToolName or GetQueryResultsToolName or GetQueryDiagnosticsToolName or ReadWorkspaceFileToolName;

    internal AgentToolDescriptor? FindDescriptor(string? name) =>
        IsAvailable(name)
            ? Descriptors.FirstOrDefault(descriptor => string.Equals(name, descriptor.Name, StringComparison.Ordinal))
            : null;

    internal string? GetSessionChannelInputSchemaJson(string providerId, string? name) =>
        FindSessionChannelDescriptor(providerId, name) is { } descriptor
            ? WithSchemaIdentity(descriptor, "input", CatalogInputSchemaJson(descriptor.Name))
            : null;

    internal string? GetSessionChannelOutputSchemaJson(string providerId, string? name) =>
        FindSessionChannelDescriptor(providerId, name) is { } descriptor
            ? WithSchemaIdentity(descriptor, "output", CatalogOutputSchemaJson(descriptor.Name))
            : null;

    private AgentToolDescriptor? FindSessionChannelDescriptor(string providerId, string? name) =>
        IsAvailable(name) ||
        (string.Equals(providerId, AgentProviderIds.ClaudeCodeSubscription, StringComparison.Ordinal) && IsAvailable(name, _claudeExposure))
            ? Descriptors.FirstOrDefault(descriptor => string.Equals(name, descriptor.Name, StringComparison.Ordinal))
            : null;

    /// <summary>Descriptor for an approved in-process product provider; its turn still bounds every invocation.</summary>
    internal AgentToolDescriptor? FindInProcessDescriptor(string providerId, string? name) =>
        name != ApproveToolName && IsProductInProcessTool(name) &&
        InProcessExposureFor(providerId) is { } exposure && IsAvailable(name, exposure)
            ? Descriptors.FirstOrDefault(descriptor => string.Equals(name, descriptor.Name, StringComparison.Ordinal))
            : null;

    internal AgentToolDescriptor? FindDescriptorForInvocation(AgentPrincipal? principal,
        AgentInvocationContext? context, string? name)
    {
        if (principal?.IsSessionChannel == true &&
            SessionScopeOf(principal) is { ProviderId: AgentProviderIds.ClaudeCodeSubscription } &&
            IsAvailable(name, _claudeExposure))
            return Descriptors.FirstOrDefault(descriptor => string.Equals(name, descriptor.Name, StringComparison.Ordinal));
        if (principal?.Origin == AgentPrincipalOrigin.Internal && context?.ProviderId is { } providerId &&
            InProcessExposureFor(providerId) is not null && _sessionTools?.NativeChatTurnScopes is { } turns)
        {
            // A closed native catalog or an expired turn must not fall back to shared metadata at release.
            var descriptor = FindInProcessDescriptor(providerId, name);
            return descriptor is not null && IsNativeProductToolInvocation(turns, context, descriptor.Name)
                ? descriptor : null;
        }
        return FindDescriptor(name);
    }

    private static bool IsNativeProductToolInvocation(IAgentNativeChatTurnScopes turns, AgentInvocationContext context,
        string name)
    {
        if (context.SessionId is not { } sessionId || context.TurnId is not { } turnId ||
            turns.Find(sessionId, turnId) is not { } turn)
            return false;
        return string.Equals(context.ProviderId, turn.ProviderId, StringComparison.Ordinal) &&
            !turn.Plan.IsBlocked && turn.Plan.ProductTools.Contains(name, StringComparer.Ordinal) &&
            turn.Permissions.IsWellFormed &&
            string.Equals(turn.Permissions.ProviderId, turn.ProviderId, StringComparison.Ordinal) &&
            IsConsentSatisfied(turn.ProviderId, turn.Permissions) &&
            (!AgentProductToolNames.ReadTools.Contains(name, StringComparer.Ordinal) ||
                turn.Permissions.EnabledReadTools?.Contains(name, StringComparer.Ordinal) == true) &&
            (!AgentProductToolNames.IsMongoDocumentRead(name) || turn.Permissions.DataSending.MongoDocuments);
    }

    private static bool IsProductInProcessTool(string? name) =>
        name is not null && name != GetCollectionSchemaToolName && name != ApproveToolName &&
            (AgentProductToolNames.ReadTools.Contains(name, StringComparer.Ordinal) ||
            name is ProposeFileEditToolName or CreateWorkspaceFileToolName or ReadWorkspaceFileToolName);

    internal AgentToolExposure? InProcessExposureFor(string providerId) => providerId switch
    {
        AgentProviderIds.GitHubCopilotSubscription => _copilotExposure,
        "local" => _localExposure,
        _ => null
    };

    // A tool is discoverable only when its stage is released, the channel authority that issues and revalidates
    // principals was composed, and its handler dependencies exist.
    private bool IsAvailable(string? name) => IsAvailable(name, _exposure);

    private bool IsAvailable(string? name, AgentToolExposure exposure) =>
        _principalAuthority is not null && exposure.Exposes(name) && name switch
    {
        ListConnectionsToolName => true,
        ListDatabasesToolName or ListCollectionsToolName => _metadata is not null,
        GetIndexesToolName or GetSearchIndexesToolName => _indexes is not null,
        GetQueryResultsToolName or GetQueryDiagnosticsToolName => _sessionTools?.WorkspaceContext is not null,
        GetCachedSchemaToolName => _sessionTools?.MetadataCache is not null,
        GetWorkspaceContextToolName => _sessionTools?.WorkspaceContext is not null,
        CreateWorkspaceFileToolName => _sessionTools is { WorkspaceContext: not null, FileCreator: not null },
        ProposeFileEditToolName => _sessionTools is { WorkspaceContext: not null, ProposalSink: not null },
        ReadWorkspaceFileToolName => _sessionTools is { WorkspaceContext: not null, FileReader: not null },
        // Available with the session scopes alone: a missing confirmation port answers deny; it never hides the tool
        // the CLI was told to call.
        ApproveToolName => _sessionTools is not null,
        _ => false
    };

    internal string? GetInputSchemaJson(string? name) =>
        FindDescriptor(name) is { } descriptor
            ? WithSchemaIdentity(descriptor, "input", CatalogInputSchemaJson(descriptor.Name))
            : null;

    internal string? GetInProcessInputSchemaJson(string providerId, string? name) =>
        FindInProcessDescriptor(providerId, name) is { } descriptor
            ? WithSchemaIdentity(descriptor, "input", CatalogInputSchemaJson(descriptor.Name))
            : null;

    /// <summary>
    /// True when the name belongs to any tool the product knows (in-process catalog or provider-native), whether or not this
    /// turn allows it. A false answer means the model invented the name.
    /// </summary>
    internal static bool IsCatalogName(string? name) =>
        name is not null && (Descriptors.Any(descriptor => string.Equals(name, descriptor.Name, StringComparison.Ordinal)) ||
            name is AgentProductToolNames.NativeRead or AgentProductToolNames.NativeGlob or AgentProductToolNames.NativeGrep or
                AgentProductToolNames.NativeBash or AgentProductToolNames.NativeEdit or AgentProductToolNames.NativeWrite or
                AgentProductToolNames.NativeWebSearch or AgentProductToolNames.NativeWebFetch);

    /// <summary>Descriptor of the in-process catalog, without the availability gate (KapiLab datasets and evaluations).</summary>
    internal static AgentToolDescriptor? InProcessDescriptor(string name) =>
        Descriptors.FirstOrDefault(descriptor => string.Equals(name, descriptor.Name, StringComparison.Ordinal));

    /// <summary>Input schema as the in-process catalog exposes it, without the availability gate (KapiLab datasets).</summary>
    internal static string? InProcessInputSchemaJson(string name) =>
        Descriptors.FirstOrDefault(descriptor => string.Equals(name, descriptor.Name, StringComparison.Ordinal)) is { } descriptor
            ? WithSchemaIdentity(descriptor, "input", CatalogInputSchemaJson(descriptor.Name))
            : null;

    internal string? GetInProcessOutputSchemaJson(string providerId, string? name) =>
        FindInProcessDescriptor(providerId, name) is { } descriptor
            ? WithSchemaIdentity(descriptor, "output", CatalogOutputSchemaJson(descriptor.Name))
            : null;

    internal string? GetOutputSchemaJson(string? name) =>
        FindDescriptor(name) is { } descriptor
            ? WithSchemaIdentity(descriptor, "output", CatalogOutputSchemaJson(descriptor.Name))
            : null;

    // Every published schema is closed and carries a versioned identity bound to the descriptor version.
    // Changing a schema requires a new descriptor version; clients must not reuse a cached schema across versions.
    private static string? WithSchemaIdentity(AgentToolDescriptor descriptor, string kind, string? schema) =>
        schema is { Length: > 1 } && schema[0] == '{'
            ? "{\"$schema\":\"https://json-schema.org/draft/2020-12/schema\",\"$id\":\"urn:esilvasoft:kapibarastudio:agent-tool:" +
              descriptor.Name + ":v" + descriptor.Version.ToString(System.Globalization.CultureInfo.InvariantCulture) +
              ":" + kind + "\"," + schema[1..]
            : null;

    internal static string? CatalogInputSchemaJson(string? name) =>
        name switch
        {
            ListConnectionsToolName => ListConnectionsInputSchema,
            ListDatabasesToolName => ListDatabasesInputSchema,
            ListCollectionsToolName => ListCollectionsInputSchema,
            GetIndexesToolName or GetSearchIndexesToolName => GetIndexesInputSchema,
            CreateWorkspaceFileToolName => CreateWorkspaceFileInputSchema,
            GetQueryResultsToolName => GetQueryResultsInputSchema,
            GetQueryDiagnosticsToolName => ListConnectionsInputSchema,
            GetCachedSchemaToolName => GetIndexesInputSchema,
            GetWorkspaceContextToolName => ListConnectionsInputSchema,
            ProposeFileEditToolName => ProposeFileEditInputSchema,
            ReadWorkspaceFileToolName => ReadWorkspaceFileInputSchema,
            ApproveToolName => ApproveInputSchema,
            _ => null
        };

    private static string? CatalogOutputSchemaJson(string? name) =>
        name switch
        {
            ListConnectionsToolName => ListConnectionsOutputSchema,
            ListDatabasesToolName or ListCollectionsToolName => NamesOutputSchema,
            GetIndexesToolName => GetIndexesOutputSchema,
            GetSearchIndexesToolName => GetSearchIndexesOutputSchema,
            CreateWorkspaceFileToolName => CreateWorkspaceFileOutputSchema,
            GetQueryResultsToolName => GetQueryResultsOutputSchema,
            GetQueryDiagnosticsToolName => GetQueryDiagnosticsOutputSchema,
            GetCachedSchemaToolName => GetCachedSchemaOutputSchema,
            GetWorkspaceContextToolName => GetWorkspaceContextOutputSchema,
            ProposeFileEditToolName => ProposeFileEditOutputSchema,
            ReadWorkspaceFileToolName => ReadWorkspaceFileOutputSchema,
            ApproveToolName => ApproveOutputSchema,
            _ => null
        };

    internal AgentMcpSessionScope? SessionScopeOf(AgentPrincipal? principal) =>
        principal is { Origin: AgentPrincipalOrigin.External } && _sessionTools is { } ports
            ? ports.SessionScopes.FindByPrincipal(principal.Id)
            : null;
}
