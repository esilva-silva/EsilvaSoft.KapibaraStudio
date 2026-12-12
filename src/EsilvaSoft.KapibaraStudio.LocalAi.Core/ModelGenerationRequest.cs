namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

public sealed record ModelGenerationRequest(string Prefix, string Suffix, int ContextTokens, int MaximumTokens, bool RequireFullContext = false)
{
    /// <summary>Zero keeps greedy decoding.</summary>
    public double Temperature { get; init; }

    /// <summary>Optional nucleus and candidate limits for model packages that declare sampling defaults.</summary>
    public double? TopP { get; init; }
    public int? TopK { get; init; }
    public int? Seed { get; init; }

    /// <summary>
    /// Whether the runtime may restart this generation on CPU when the accelerated provider fails before the first
    /// chunk. A multi-step turn clears it after its first step so the device does not change mid-turn.
    /// </summary>
    public bool AllowAccelerationFallback { get; init; } = true;

    /// <summary>
    /// Optional ceiling of the generator window (<c>max_length</c>: prompt plus new tokens) imposed by the caller, such
    /// as a local agent profile. Checked before the generator is created; null keeps only the model's own window.
    /// </summary>
    public int? MaxLength { get; init; }

    /// <summary>
    /// Prompt já tokenizado, no formato do modelo carregado (marcadores FIM inclusos). Quando presente, o runtime o
    /// usa como está e não tokeniza <see cref="Prefix"/>/<see cref="Suffix"/> de novo — quem montou o contexto na
    /// Fase 3 já pagou esse custo. O runtime continua validando se o prompt cabe na janela do modelo.
    /// </summary>
    public IReadOnlyList<int>? PromptTokens { get; init; }

    /// <summary>Chat renderizado pelo adapter enquanto o modelo está sob a mesma operação de geração.</summary>
    public ModelChatPrompt? ChatPrompt { get; init; }

    /// <summary>
    /// Sequências de parada por texto, além dos tokens de parada do próprio modelo. A geração para no primeiro passo
    /// em que o texto acumulado contém uma delas; o texto do pedaço em que a sequência apareceu é entregue.
    /// </summary>
    public IReadOnlyList<string>? StopSequences { get; init; }

    /// <summary>
    /// Sessão de reuso experimental em CPU. Desligado por padrão; exige configuração e homologação do pacote.
    /// </summary>
    public PrefixCacheState? PrefixCache { get; init; }
}
