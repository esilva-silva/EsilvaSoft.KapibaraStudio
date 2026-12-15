using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentModelRunSummary(int Tasks, int Passed, int Completed, int ToolCalls, int ToolCallsSucceeded,
    double PassRate, double DurationMsMean)
{
    /// <summary>Média e percentil 95 do tempo até a primeira resposta, sobre as execuções que responderam.</summary>
    public double? FirstAnswerMsMean { get; init; }
    public double? FirstAnswerMsP95 { get; init; }
    /// <summary>Execuções que terminaram por envelope inválido, tool fora do plano ou limite de chamadas.</summary>
    public int InvalidToolCallTurns { get; init; }
    /// <summary>Execuções com ao menos um bloco de raciocínio cortado pelo orçamento.</summary>
    public int ReasoningBudgetExceededTurns { get; init; }
    /// <summary>Taxa de aprovação por semente, na ordem pedida; vazio quando a rodada não fixou sementes.</summary>
    public IReadOnlyList<AgentModelSeedSummary> BySeed { get; init; } = [];
}
