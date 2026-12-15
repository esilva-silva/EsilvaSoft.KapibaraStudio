using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceToolOperation(Action<bool> setRunning, Action<string> setStatus, Action<string> setFooter, Action<string> setError)
{
    private CancellationTokenSource? _operationCancellation;

    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);

    internal void Cancel() => _operationCancellation?.Cancel();

    internal async Task<bool> RunAsync(Func<CancellationToken, Task> operation)
    {
        var ownsCancellation = _operationCancellation is null;
        var cancellation = _operationCancellation ?? new CancellationTokenSource();

        if (ownsCancellation)
        {
            _operationCancellation = cancellation;
            setRunning(true);
            setFooter(T("operationInProgress"));
        }

        var keepTerminalFooter = false;
        try
        {
            await operation(cancellation.Token);
            return true;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            setStatus(T("operationCancelledByUser"));
            setFooter(T("operationNotReverted"));
            keepTerminalFooter = true;
            return false;
        }
        catch (Exception exception)
        {
            setError(DesktopOperationErrorMessages.Describe(exception));
            keepTerminalFooter = true;
            return false;
        }
        finally
        {
            if (ownsCancellation)
            {
                _operationCancellation = null;
                setRunning(false);
                cancellation.Dispose();
                if (!keepTerminalFooter)
                {
                    setFooter(T("localWorkspaceFooter"));
                }
            }
        }
    }
}
