using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Testing;


/// <summary>Vocabulário dos roteiros: pedaços de texto, tokens de raciocínio, envelope de chamada e o pacote de agente de teste.</summary>
internal static class LocalAgentScript
{
    public const int ThinkStart = 151667;
    public const int ThinkEnd = 151668;
    public const string ForceClose = "\n</think>\n\n";

    public static GeneratedChunk Text(string text) => new(text, 0, false) { TokenId = 1 };
    public static GeneratedChunk Token(int id) => new("", 0, false) { TokenId = id };
    public static string Call(string name, string arguments = "{}") =>
        "<tool_call>{\"name\":\"" + name + "\",\"arguments\":" + arguments + "}</tool_call>";

    /// <summary>Pacote de agente Qwen3 sintético: resposta de 32 tokens, raciocínio 8 por passo e 12 por turno.</summary>
    public static LocalModelDefinition AgentModel(string? contract = LocalAgentPromptBuilder.ContractId, string toggle = "hard",
        int maxToolCalls = 2, int maxResultBytes = 64) =>
        new("agent-test", "Agente de teste", "models", "Qwen3")
        {
            PromptFormat = LocalModelPromptFormats.Qwen3ChatMlTools,
            Capabilities = LocalModelCapabilities.Chat | LocalModelCapabilities.Agent | LocalModelCapabilities.Tools | LocalModelCapabilities.Reasoning,
            Metadata = new LocalModelMetadata
            {
                AgentContract = contract,
                Agent = new("qwen3-chatml-tools-v1", "chat_template.jinja", "qwen-hermes-json", "kapibara-tools-2026-10",
                    maxToolCalls, maxResultBytes, null),
                Reasoning = new(true, "think-tags", ThinkStart, ThinkEnd, DefaultEnabled: true, toggle, "", new(8, 1, 64),
                    TurnBudgetTokens: 12, "force-close", ForceClose, "strip", new string('0', 64)),
                AgentGeneration = new(32, new(0.6, 0.95, 20), new(0.7, 0.8, 20)),
            },
        };
}
