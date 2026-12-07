namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>
/// Família de prompt de um pacote de agente local: o que muda entre modelos (tipo do genai_config, marcadores de papel
/// exigidos no tokenizer, sequências de parada e contrato), mantendo o mesmo protocolo de tools (JSON Hermes dentro de
/// <c>&lt;tool_call&gt;</c>) e o mesmo formato de raciocínio (<c>&lt;think&gt;</c>, IDs declarados no metadata).
/// O texto do prompt vem sempre do <c>chat_template.jinja</c> do pacote; a família só diz como reconhecê-lo e validá-lo.
/// </summary>
public sealed record AgentPromptFamily(
    string PromptFormat,
    string ContractId,
    string ModelType,
    string Architecture,
    string Description,
    IReadOnlyList<string> RequiredChatTokens,
    IReadOnlyList<string> StopSequences)
{
    /// <summary>Formato de chamada de tool aceito no bloco <c>agent</c> do metadata (o parser do agente lê só este).</summary>
    public const string ToolCallFormat = "qwen-hermes-json";

    /// <summary>Formato de raciocínio aceito no bloco <c>reasoning</c> do metadata.</summary>
    public const string ReasoningFormat = "qwen3-think";
}

/// <summary>Famílias de prompt de agente suportadas por esta versão do aplicativo.</summary>
public static class AgentPromptFamilies
{
    /// <summary>Qwen3 ChatML (contrato <c>local-agent-qwen3-v1</c>), a família de referência.</summary>
    public static readonly AgentPromptFamily Qwen3 = new(
        LocalModelPromptFormats.Qwen3ChatMlTools, "local-agent-qwen3-v1", "qwen3", "Qwen3", "Qwen3 ChatML (qwen3)",
        ["<|im_start|>", "<|im_end|>"], ["<|im_end|>", "<|endoftext|>"]);

    /// <summary>DeepSeek-R1-0528-Qwen3-8B: arquitetura qwen3 com os papéis do DeepSeek e o protocolo de tools do Qwen3.</summary>
    public static readonly AgentPromptFamily DeepSeekR1Qwen3 = new(
        LocalModelPromptFormats.DeepSeekR1Qwen3Tools, "local-agent-r1q3-v1", "qwen3", "Qwen3", "DeepSeek-R1 sobre Qwen3 (qwen3)",
        ["<｜User｜>", "<｜Assistant｜>", "<｜end▁of▁sentence｜>"], ["<｜end▁of▁sentence｜>"]);

    /// <summary>Qwen3.5 (texto), ChatML com o protocolo de tools do Qwen3.</summary>
    public static readonly AgentPromptFamily Qwen35 = new(
        LocalModelPromptFormats.Qwen35ChatMlTools, "local-agent-qwen35-v1", "qwen3_5", "Qwen3.5", "Qwen3.5 ChatML (qwen3_5)",
        ["<|im_start|>", "<|im_end|>"], ["<|im_end|>", "<|endoftext|>"]);

    public static IReadOnlyList<AgentPromptFamily> All { get; } = [Qwen3, DeepSeekR1Qwen3, Qwen35];

    public static AgentPromptFamily? ForPromptFormat(string? promptFormat) =>
        All.FirstOrDefault(family => string.Equals(family.PromptFormat, promptFormat, StringComparison.Ordinal));

    public static AgentPromptFamily? ForContract(string? contractId) =>
        All.FirstOrDefault(family => string.Equals(family.ContractId, contractId, StringComparison.Ordinal));

    /// <summary>True quando algum pacote de agente pode declarar este <c>model.type</c> do genai_config.</summary>
    public static bool IsAgentModelType(string? modelType) =>
        All.Any(family => string.Equals(family.ModelType, modelType, StringComparison.Ordinal));
}
