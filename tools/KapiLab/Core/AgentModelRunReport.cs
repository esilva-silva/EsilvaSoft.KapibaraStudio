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

internal sealed record AgentModelRunReport(string Schema, string Package, string Model, string? Provider, string? Backend,
    bool GrantsSynthetic, string FixtureSha256, AgentModelRunSummary Summary, IReadOnlyList<AgentModelRunTaskResult> Tasks, string IdeCommit, string GenAi)
{
    /// <summary>Se a rodada pediu sessão de geração por turno (reuso de KV entre os passos); medição de laboratório.</summary>
    public bool SessionMode { get; init; }
    /// <summary>Sementes e modo de raciocínio pedidos para a rodada; "default" mantém o padrão do pacote e da tarefa.</summary>
    public IReadOnlyList<int> Seeds { get; init; } = [];
    public string Thinking { get; init; } = "default";
    public int? ThinkBudgetTokens { get; init; }
}
