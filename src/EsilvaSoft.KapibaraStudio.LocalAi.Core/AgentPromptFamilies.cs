namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>Famílias de prompt de agente suportadas por esta versão do aplicativo.</summary>
public static class AgentPromptFamilies
{
    /// <summary>Qwen3 ChatML (contrato <c>local-agent-qwen3-v1</c>), a família de referência.</summary>
    public static readonly AgentPromptFamily Qwen3 = new(
        LocalModelPromptFormats.Qwen3ChatMlTools, "local-agent-qwen3-v1", "qwen3", "Qwen3", "Qwen3 ChatML (qwen3)",
        ["<|im_start|>", "<|im_end|>"], ["<|im_end|>", "<|endoftext|>"])
    {
        ToolResultsV2ContractId = "local-agent-qwen3-v2",
    };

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
        All.FirstOrDefault(family => family.SupportsContract(contractId));

    /// <summary>True quando algum pacote de agente pode declarar este <c>model.type</c> do genai_config.</summary>
    public static bool IsAgentModelType(string? modelType) =>
        All.Any(family => string.Equals(family.ModelType, modelType, StringComparison.Ordinal));
}
