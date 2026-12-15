namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Kind of a context chip. Persisted by name (append-only).</summary>
public enum AgentAttachmentKind
{
    /// <summary>Active editor buffer (unsaved text included), captured synchronously before the send.</summary>
    ActiveFile = 0,

    /// <summary>A file inside the workspace folder.</summary>
    WorkspaceFile = 1,

    /// <summary>A file outside the workspace, picked in the native dialog; only when permitted.</summary>
    ExternalFile = 2,

    /// <summary>Connection › database › collection of the originating tab (names only).</summary>
    TabMetadata = 3,
}
