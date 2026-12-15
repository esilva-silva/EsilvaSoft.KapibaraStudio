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


/// <summary>Recorte de um alvo por cenário de editor: é onde o tamanho do prompt aparece separado.</summary>
public sealed record AiRuntimeScenarioReport
{
    /// <summary>Cenário medido.</summary>
    public required string ScenarioId { get; init; }

    /// <summary>Casos gerados neste cenário.</summary>
    public required int Cases { get; init; }

    /// <summary>Tokens autorizados do prompt; constante dentro do cenário, por construção do contrato.</summary>
    public required int PromptTokens { get; init; }

    /// <summary>Tokens gerados.</summary>
    public required AiMetricSummary GeneratedTokens { get; init; }

    /// <summary>TTFT relatado pelo runtime, em milissegundos.</summary>
    public required AiMetricSummary TimeToFirstToken { get; init; }

    /// <summary>Primeiro texto observado pelo harness, em milissegundos.</summary>
    public required AiMetricSummary ObservedFirstText { get; init; }

    /// <summary>Tempo total da geração, em milissegundos.</summary>
    public required AiMetricSummary Total { get; init; }

    /// <summary>Tokens por segundo do decode.</summary>
    public required AiMetricSummary TokensPerSecond { get; init; }
}
