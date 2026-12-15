using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ControlledConsoleHistory : IConsoleHistoryRepository
{
    internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource<IReadOnlyList<ConsoleHistoryEntry>> First { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal IReadOnlyList<ConsoleHistoryEntry> Later { get; set; } = [];
    private int _calls;

    public Task SaveConsoleHistoryAsync(ConsoleHistoryEntry entry, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<IReadOnlyList<ConsoleHistoryEntry>> GetConsoleHistoryAsync(int maximum = 100, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _calls) != 1) return Task.FromResult(Later);
        Entered.TrySetResult();
        return First.Task;
    }
}
