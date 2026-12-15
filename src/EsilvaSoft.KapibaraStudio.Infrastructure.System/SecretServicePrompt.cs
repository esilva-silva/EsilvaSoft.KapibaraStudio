using EsilvaSoft.KapibaraStudio.Application;
using Tmds.DBus.Protocol;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;


internal static class SecretServicePrompt
{
    public static async Task<SecretServicePromptResult> WaitAsync(
        Func<Action<SecretServicePromptResult?, Exception?>, Task<IDisposable>> observe,
        Func<Task> show, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Keep observer failures as data so a concurrent failing Prompt() cannot leave an unobserved
        // faulted task behind when disposal also completes the observer.
        var completion = new TaskCompletionSource<(SecretServicePromptResult? Result, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = await observe((result, error) =>
        {
            if (error is not null)
            {
                completion.TrySetResult((null, error));
            }
            else if (result is not null)
            {
                completion.TrySetResult((result, null));
            }
        }).ConfigureAwait(false);
        // AddMatch has completed before Prompt: Completed can arrive before the method reply.
        await show().ConfigureAwait(false);
        var completed = await completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        if (completed.Error is not null)
        {
            throw new SecretServiceException(LinuxSecretServiceSecretStore.MapFailure(completed.Error));
        }

        return completed.Result!;
    }
}
