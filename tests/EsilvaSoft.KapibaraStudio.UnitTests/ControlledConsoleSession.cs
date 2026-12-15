using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ControlledConsoleSession(TimeSpan deadline) : IConsoleDatabaseSession
{
    private int _disposeCount;
    public int DisposeCount => Volatile.Read(ref _disposeCount);
    public TaskCompletionSource<(ConsoleOperation Operation, CancellationToken Token)> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource<string> Reply { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<string> ExecuteAsync(ConsoleOperation operation, CancellationToken cancellationToken)
    {
        Started.SetResult((operation, cancellationToken));
        // O servidor pode entregar uma resposta que já estava em trânsito quando recebeu o cancelamento.
        return Reply.Task.WaitAsync(deadline, CancellationToken.None);
    }

    public void Dispose() => Interlocked.Increment(ref _disposeCount);
}
