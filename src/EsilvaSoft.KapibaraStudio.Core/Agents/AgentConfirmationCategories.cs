namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Categories of tool operations governed by the provider permission prompt.
/// </summary>
[Flags]
public enum AgentConfirmationCategories
{
    None = 0,

    /// <summary><c>list_connections</c>, <c>list_databases</c>, <c>list_collections</c>, <c>get_indexes</c>, <c>get_cached_schema</c>.</summary>
    MongoMetadataRead = 1,

    /// <summary><c>get_workspace_context</c>.</summary>
    WorkspaceContextRead = 2,

    /// <summary>Provider-native file reads (Claude Code Read/Glob/Grep).</summary>
    NativeFileRead = 4,

    /// <summary><c>propose_file_edit</c>.</summary>
    EditProposal = 8,

    /// <summary>MongoDB document-value reads sent to the external agent.</summary>
    MongoDocumentRead = 128,

    /// <summary>Native shell or command execution.</summary>
    NativeCommand = 16,

    /// <summary>Native file editing/writing.</summary>
    NativeFileWrite = 32,

    /// <summary>Native network tools.</summary>
    NativeNetwork = 64,

    All = MongoMetadataRead | WorkspaceContextRead | NativeFileRead | EditProposal | NativeCommand | NativeFileWrite | NativeNetwork | MongoDocumentRead,
}
