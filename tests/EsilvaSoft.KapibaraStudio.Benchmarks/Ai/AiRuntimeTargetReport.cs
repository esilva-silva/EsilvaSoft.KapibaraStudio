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


/// <summary>Resultado agregado de um alvo: um pacote em um acelerador.</summary>
public sealed record AiRuntimeTargetReport
{
    /// <summary>Identificador do alvo.</summary>
    public required string TargetId { get; init; }

    /// <summary>Pacote medido.</summary>
    public required string PackageId { get; init; }

    /// <summary>Acelerador pedido.</summary>
    public required AiAccelerationMode RequestedHardware { get; init; }

    /// <summary>Backend efetivo relatado pelo runtime depois da carga.</summary>
    public required string EffectiveProvider { get; init; }

    /// <summary>Origem da evidência deste alvo.</summary>
    public required AiRuntimeEvidence Evidence { get; init; }

    /// <summary>Tempo de carga do pacote, em milissegundos; zero quando o alvo não chegou a carregar.</summary>
    public required double LoadMilliseconds { get; init; }

    /// <summary>Working set do processo logo depois da carga, em bytes.</summary>
    public required long WorkingSetAfterLoadBytes { get; init; }

    /// <summary>Maior working set observado no processo durante o alvo, em bytes.</summary>
    public required long PeakWorkingSetBytes { get; init; }

    /// <summary>Casos cronometrados.</summary>
    public required int Cases { get; init; }

    /// <summary>Casos que geraram texto.</summary>
    public required int GeneratedCases { get; init; }

    /// <summary>TTFT relatado pelo runtime, em milissegundos.</summary>
    public required AiMetricSummary TimeToFirstToken { get; init; }

    /// <summary>TTFT observado pelo harness (fila inclusa), em milissegundos.</summary>
    public required AiMetricSummary ObservedFirstText { get; init; }

    /// <summary>Tempo total da geração, em milissegundos.</summary>
    public required AiMetricSummary Total { get; init; }

    /// <summary>Tokens por segundo do decode.</summary>
    public required AiMetricSummary TokensPerSecond { get; init; }

    /// <summary>Montagem do contexto, em microssegundos.</summary>
    public required AiMetricSummary ContextMicroseconds { get; init; }

    /// <summary>Tokenização do prompt, em microssegundos.</summary>
    public required AiMetricSummary TokenizationMicroseconds { get; init; }

    /// <summary>Tokens autorizados do prompt.</summary>
    public required AiMetricSummary PromptTokens { get; init; }

    /// <summary>Tokens gerados.</summary>
    public required AiMetricSummary GeneratedTokens { get; init; }

    /// <summary>Working set ao fim de cada caso, em bytes.</summary>
    public required AiMetricSummary WorkingSetBytes { get; init; }

    /// <summary>Recusas por desfecho; só aparece o que aconteceu.</summary>
    public required IReadOnlyDictionary<string, int> Failures { get; init; }

    /// <summary>Mensagem da primeira recusa, quando houve; ajuda a explicar um alvo sem números.</summary>
    public string FirstFailureMessage { get; init; } = "";

    /// <summary>
    /// Recorte por cenário. Sem ele um alvo com contextos de 85 e de 1 594 tokens publica um desvio padrão maior que
    /// a própria média e parece máquina instável, quando a amostra é multimodal por construção.
    /// </summary>
    public required IReadOnlyList<AiRuntimeScenarioReport> Scenarios { get; init; }

    /// <summary>Agrega as medições cronometradas de um alvo.</summary>
    public static AiRuntimeTargetReport Aggregate(AiRuntimeTarget target, AiRuntimeEvidence evidence, string effectiveProvider,
        double loadMilliseconds, long workingSetAfterLoad, long peakWorkingSet, IReadOnlyList<AiRuntimeMeasurement> measurements)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(measurements);
        var generated = measurements.Where(measurement => measurement.Outcome == AiRuntimeOutcome.Generated).ToArray();
        var failed = measurements.Where(measurement => measurement.Outcome != AiRuntimeOutcome.Generated).ToArray();
        var prepared = measurements.Where(measurement => measurement.ContextMicroseconds > 0).ToArray();
        return new()
        {
            TargetId = target.Id,
            PackageId = target.PackageId,
            RequestedHardware = target.Hardware,
            EffectiveProvider = effectiveProvider,
            Evidence = evidence,
            LoadMilliseconds = loadMilliseconds,
            WorkingSetAfterLoadBytes = workingSetAfterLoad,
            PeakWorkingSetBytes = peakWorkingSet,
            Cases = measurements.Count,
            GeneratedCases = generated.Length,
            TimeToFirstToken = AiMetricSummary.Of(generated.Where(m => m.TimeToFirstTokenMilliseconds.HasValue)
                .Select(m => m.TimeToFirstTokenMilliseconds!.Value)),
            ObservedFirstText = AiMetricSummary.Of(generated.Select(m => m.ObservedFirstTextMilliseconds)),
            Total = AiMetricSummary.Of(generated.Select(m => m.TotalMilliseconds)),
            TokensPerSecond = AiMetricSummary.Of(generated.Where(m => m.TokensPerSecond.HasValue).Select(m => m.TokensPerSecond!.Value)),
            // A fase de contexto só conta onde ela aconteceu: um alvo recusado na carga nunca montou prompt, e
            // registrá-lo como "0 µs de contexto" inventaria uma amostra rápida que ninguém mediu.
            ContextMicroseconds = AiMetricSummary.Of(prepared.Select(m => m.ContextMicroseconds)),
            TokenizationMicroseconds = AiMetricSummary.Of(prepared.Select(m => m.TokenizationMicroseconds)),
            PromptTokens = AiMetricSummary.Of(prepared.Select(m => m.PromptTokens)),
            GeneratedTokens = AiMetricSummary.Of(generated.Select(m => m.GeneratedTokens)),
            WorkingSetBytes = AiMetricSummary.Of(generated.Select(m => (double)m.WorkingSetBytes)),
            Failures = failed.GroupBy(m => m.Outcome.ToString())
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal),
            FirstFailureMessage = failed.Length == 0 ? "" : failed[0].Message,
            Scenarios = [.. generated.GroupBy(m => m.ScenarioId, StringComparer.Ordinal)
                .Select(group => new AiRuntimeScenarioReport
                {
                    ScenarioId = group.Key,
                    Cases = group.Count(),
                    PromptTokens = group.First().PromptTokens,
                    GeneratedTokens = AiMetricSummary.Of(group.Select(m => m.GeneratedTokens)),
                    TimeToFirstToken = AiMetricSummary.Of(group.Where(m => m.TimeToFirstTokenMilliseconds.HasValue)
                        .Select(m => m.TimeToFirstTokenMilliseconds!.Value)),
                    ObservedFirstText = AiMetricSummary.Of(group.Select(m => m.ObservedFirstTextMilliseconds)),
                    Total = AiMetricSummary.Of(group.Select(m => m.TotalMilliseconds)),
                    TokensPerSecond = AiMetricSummary.Of(group.Where(m => m.TokensPerSecond.HasValue).Select(m => m.TokensPerSecond!.Value))
                })]
        };
    }
}
