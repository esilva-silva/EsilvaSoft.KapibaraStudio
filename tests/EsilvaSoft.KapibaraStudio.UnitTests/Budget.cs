using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class Budget(long budget, long usage, bool estimate = false) : IGpuMemoryBudgetProbe
{
    public int Calls { get; private set; }
    public Task<GpuBudgetResult> QueryAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(GpuBudgetResult.Of(new("GPU", budget, usage, budget) { IsEstimate = estimate }));
    }
}
