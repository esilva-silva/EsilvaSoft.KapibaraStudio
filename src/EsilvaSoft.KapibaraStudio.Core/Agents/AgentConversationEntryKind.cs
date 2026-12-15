namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Kind of a persisted conversation entry. Persisted by name (append-only).</summary>
public enum AgentConversationEntryKind
{
    UserMessage = 0,
    AssistantMessage = 1,

    /// <summary>Summarized tool card: name and outcome only, never arguments or results.</summary>
    ToolCall = 2,

    /// <summary>Visible product notice (e.g. resume fallback, cancellation), in pt-BR.</summary>
    Notice = 3,

    /// <summary>Reference to an edit proposal (<see cref="AgentConversationEntry.ProposalId"/>); texts are not kept.</summary>
    EditProposal = 4,

    /// <summary>Opt-in, expiring local model reasoning; never tool output, audit data, or a provider conversation.</summary>
    ReasoningText = 5,
}
