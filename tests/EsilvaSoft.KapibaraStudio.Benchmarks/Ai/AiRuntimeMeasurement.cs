using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>Uma execução cronometrada de um caso: uma repetição, um alvo, um cenário.</summary>
public sealed record AiRuntimeMeasurement
{
    /// <summary>Alvo medido (pacote e acelerador).</summary>
    public required string TargetId { get; init; }

    /// <summary>Cenário medido.</summary>
    public required string ScenarioId { get; init; }

    /// <summary>Repetição, a partir de zero; as de aquecimento não entram no relatório.</summary>
    public required int Repetition { get; init; }

    /// <summary>Desfecho do caso.</summary>
    public required AiRuntimeOutcome Outcome { get; init; }

    /// <summary>Tokens autorizados do prompt, contados pelo tokenizador do pacote.</summary>
    public int PromptTokens { get; init; }

    /// <summary>Tokens gerados pelo modelo.</summary>
    public int GeneratedTokens { get; init; }

    /// <summary>Montagem do contexto sob orçamento (contrato, fatos, corte, contagem exata), em microssegundos.</summary>
    public double ContextMicroseconds { get; init; }

    /// <summary>Tokenização do prompt final pelo construtor do formato, em microssegundos.</summary>
    public double TokenizationMicroseconds { get; init; }

    /// <summary>
    /// Tempo até o primeiro token relatado pelo runtime; ausente quando o runtime não o mede ou não houve geração.
    /// </summary>
    public double? TimeToFirstTokenMilliseconds { get; init; }

    /// <summary>
    /// Tempo de relógio, medido pelo harness, entre o pedido e o primeiro pedaço com texto. Inclui fila e despacho;
    /// é o número que se parece com o que o usuário espera, e por isso é reportado ao lado do do runtime.
    /// </summary>
    public double ObservedFirstTextMilliseconds { get; init; }

    /// <summary>Tempo total da geração, medido pelo harness, em milissegundos.</summary>
    public double TotalMilliseconds { get; init; }

    /// <summary>Tokens por segundo do trecho de decode, quando houve tokens suficientes para calcular.</summary>
    public double? TokensPerSecond { get; init; }

    /// <summary>Working set do processo ao fim do caso, em bytes.</summary>
    public long WorkingSetBytes { get; init; }

    /// <summary>Provider efetivo relatado pelo runtime.</summary>
    public string Provider { get; init; } = "";

    /// <summary>Mensagem da recusa, quando houve; nunca contém texto do editor.</summary>
    public string Message { get; init; } = "";
}
