using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>History includes the current user message and in-progress tool steps when replaying a generation.</summary>
public sealed record LocalAgentPromptInput(string? SystemPromptExtra, string UserMessage, string? AuthorizedContext,
    IReadOnlyList<AgentContextAttachment> Attachments, IReadOnlyList<LocalAgentToolDefinition> Tools,
    IReadOnlyList<ModelChatMessage> History, bool ReasoningEnabled);
