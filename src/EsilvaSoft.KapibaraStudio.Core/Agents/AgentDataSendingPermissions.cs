namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Which data categories may be sent to the provider (the user message is always sent once consent exists).</summary>
public sealed record AgentDataSendingPermissions
{
    /// <summary>Active editor buffer (unsaved text included).</summary>
    public bool ActiveFile { get; init; } = true;

    /// <summary>Files of the workspace folder, attached by the user or read by native tools.</summary>
    public bool WorkspaceFiles { get; init; } = true;

    /// <summary>Files outside the workspace, picked in the native dialog. Off by default.</summary>
    public bool ExternalAttachments { get; init; }

    /// <summary>Connection › database › collection names of the originating tab.</summary>
    public bool TabMetadata { get; init; } = true;

    /// <summary>
    /// Schema inferred by the autocomplete cache (<c>get_cached_schema</c>). Off by default: field names come from
    /// sampled documents and dynamic keys may themselves be data (e.g. e-mails used as keys).
    /// </summary>
    public bool InferredSchema { get; init; }

    /// <summary>Previously executed query results and diagnostics, read from the originating tab. Off by default.</summary>
    public bool MongoDocuments { get; init; }
}
