namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>The budget of the DirectML adapter, or why there is none. Never falls back to CPU memory.</summary>
public sealed record GpuBudgetResult(GpuMemoryBudget? Budget, GpuBudgetUnavailableReason Reason)
{
    public static GpuBudgetResult Unavailable(GpuBudgetUnavailableReason reason) => new(null, reason);
    public static GpuBudgetResult Of(GpuMemoryBudget budget) => new(budget ?? throw new ArgumentNullException(nameof(budget)), GpuBudgetUnavailableReason.None);
}
