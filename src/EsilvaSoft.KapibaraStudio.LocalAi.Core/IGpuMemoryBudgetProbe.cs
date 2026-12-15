namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>Reads the live video memory budget of the adapter DirectML runs on.</summary>
public interface IGpuMemoryBudgetProbe
{
    Task<IReadOnlyList<GpuMemoryBudget>> QueryAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<GpuMemoryBudget>>([]);

    Task<GpuBudgetResult> QueryAsync(CancellationToken cancellationToken = default);
}
