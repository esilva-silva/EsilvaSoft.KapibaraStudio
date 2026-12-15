namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>State of a stored conversation as seen by a listing.</summary>
public enum AgentConversationSummaryState
{
    Readable = 0,

    /// <summary>The document exists but cannot be read; it is shown as such and never overwritten.</summary>
    Unreadable = 1,

    /// <summary>Written by a newer format; read-only for this version.</summary>
    UnsupportedVersion = 2,
}
