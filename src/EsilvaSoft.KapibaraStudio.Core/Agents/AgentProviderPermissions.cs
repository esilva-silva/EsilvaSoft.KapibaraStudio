namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Persistent permissions of one provider, edited in the Permissions window. Versioned and saved with optimistic
/// concurrency by <see cref="Revision"/>. Nothing is sent before <see cref="ExternalDestinationConsentAt"/> is set.
/// MongoDB write tools are unavailable in this version: no field can enable them.
/// </summary>
public sealed record AgentProviderPermissions
{
    public const int CurrentFormatVersion = 2;
    public const int DefaultMaximumToolCallsPerTurn = 100;

    /// <summary>
    /// Product read tools enabled by default. They expose metadata only (names, indexes, cached schema, workspace
    /// context), never documents; they stay unreachable until consent exists, and <c>get_cached_schema</c> also needs
    /// <see cref="AgentDataSendingPermissions.InferredSchema"/>.
    /// </summary>
    public static IReadOnlyList<string> DefaultEnabledReadTools { get; } =
    [
        "list_connections", "list_databases", "list_collections", "get_indexes", "get_search_indexes", "get_cached_schema",
        "get_workspace_context",
    ];

    public int FormatVersion { get; init; } = CurrentFormatVersion;

    public required string ProviderId { get; init; }

    /// <summary>0 means never stored.</summary>
    public long Revision { get; init; }

    /// <summary>When the user consented to sending data to the provider's external destination; null blocks every send.</summary>
    public DateTimeOffset? ExternalDestinationConsentAt { get; init; }

    public AgentDataSendingPermissions DataSending { get; init; } = new();

    public AgentWorkspacePermissions Workspace { get; init; } = new();

    /// <summary>Provider-native Read/Glob/Grep inside the workspace folder (subject to the exclusions).</summary>
    public bool NativeFileRead { get; init; } = true;

    /// <summary>Native shell/command tool; every call requires individual approval by default.</summary>
    public bool NativeCommandExecution { get; init; }

    /// <summary>Allows product creation of new workspace files; every call requires individual approval. Native Edit/Write remain unavailable.</summary>
    public bool NativeFileWrite { get; init; }

    /// <summary>Native network tools; every call requires individual approval by default.</summary>
    public bool NativeNetwork { get; init; }

    public AgentEditProposalPermissions EditProposals { get; init; } = new();

    public AgentAutomaticContextPermissions AutomaticContext { get; init; } = new();

    public AgentConnectionScope ConnectionScope { get; init; } = AgentConnectionScope.All;

    /// <summary>Used only when <see cref="ConnectionScope"/> is <see cref="AgentConnectionScope.Selected"/>.</summary>
    public IReadOnlyList<Guid> SelectedConnectionIds { get; init; } = [];

    /// <summary>Product read tool names the user enabled; unknown names are ignored by the policy.</summary>
    public IReadOnlyList<string> EnabledReadTools { get; init; } = DefaultEnabledReadTools;

    /// <summary>Product registry calls per turn for Copilot and local agent; null disables this limit. Captured before the turn starts.</summary>
    public int? MaximumToolCallsPerTurn { get; init; } = DefaultMaximumToolCallsPerTurn;

    /// <summary>Categories that ask for confirmation in the Agent and Planning modes (other modes override it).</summary>
    public AgentConfirmationCategories ConfirmationCategories { get; init; } = AgentConfirmationCategories.None;

    /// <summary>Opt-out: when false, conversations are not persisted.</summary>
    public bool KeepHistory { get; init; } = true;

    public AgentOperationMode DefaultMode { get; init; } = AgentOperationMode.Agent;

    public string? DefaultModel { get; init; }

    public bool HasExternalDestinationConsent => ExternalDestinationConsentAt is not null;

    /// <summary>
    /// True when every section is present, every enum value is defined, the format version is supported and the provider
    /// ID is set. Consumers (mode policy, attachment resolver) treat a malformed value as the most restrictive case
    /// (nothing is sent) instead of substituting permissive defaults. A null <see cref="AgentWorkspacePermissions.Exclusions"/>
    /// or <see cref="EnabledReadTools"/> is tolerated: the former means the defaults, the latter no read tool.
    /// </summary>
    public bool IsWellFormed =>
        FormatVersion is >= 1 and <= CurrentFormatVersion &&
        !string.IsNullOrWhiteSpace(ProviderId) &&
        DataSending is not null && Workspace is not null && EditProposals is not null && AutomaticContext is not null &&
        Enum.IsDefined(ConnectionScope) && Enum.IsDefined(DefaultMode) &&
        (ConfirmationCategories & ~AgentConfirmationCategories.All) == 0 &&
        (MaximumToolCallsPerTurn is null or > 0) &&
        (ConnectionScope != AgentConnectionScope.Selected || SelectedConnectionIds is not null);

    /// <summary>Conservative defaults: no consent (nothing is sent), history kept, reads limited to metadata.</summary>
    public static AgentProviderPermissions Default(string providerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        return new AgentProviderPermissions { ProviderId = providerId };
    }
}
