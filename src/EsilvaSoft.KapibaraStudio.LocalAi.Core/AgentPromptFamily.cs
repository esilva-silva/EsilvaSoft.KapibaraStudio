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

    /// <summary>
    /// Contrato opcional com o mesmo prompt de <see cref="ContractId"/> e respostas de tools v2 (envelope
    /// <c>ok/cut/next</c>, JSON compacto ou TOON); null quando a família não o oferece.
    /// </summary>
    public string? ToolResultsV2ContractId { get; init; }

    /// <summary>True para os contratos de agente que esta família serve.</summary>
    public bool SupportsContract(string? contractId) =>
        string.Equals(contractId, ContractId, StringComparison.Ordinal) ||
        ToolResultsV2ContractId is not null && string.Equals(contractId, ToolResultsV2ContractId, StringComparison.Ordinal);
}
