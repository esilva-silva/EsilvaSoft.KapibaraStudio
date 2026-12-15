using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;
using ScriptedRuntime = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentRuntime;
using Step = EsilvaSoft.KapibaraStudio.Testing.ScriptedAgentStep;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FixedBudget(GpuBudgetResult result) : IGpuMemoryBudgetProbe
{
    public Task<IReadOnlyList<GpuMemoryBudget>> QueryAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<GpuMemoryBudget>>(result.Budget is { } gpu ? [gpu] : []);
    public Task<GpuBudgetResult> QueryAsync(CancellationToken cancellationToken = default) => Task.FromResult(result);
}
