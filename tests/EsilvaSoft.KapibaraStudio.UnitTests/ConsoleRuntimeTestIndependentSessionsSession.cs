using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ConsoleRuntimeTestIndependentSessionsSession(ConsoleRuntimeTestIndependentSessions owner, int number, Action markDisposed) : IConsoleDatabaseSession
{
    public async Task<string> ExecuteAsync(ConsoleOperation operation, CancellationToken cancellationToken)
    {
        if (number == 1)
        {
            owner.FirstStarted.SetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        else
        {
            owner.SecondStarted.SetResult();
            await owner.ReleaseSecond.Task.WaitAsync(cancellationToken);
        }
        return """{"value":[{"name":"captured"}],"truncated":false}""";
    }

    public void Dispose() => markDisposed();
}
