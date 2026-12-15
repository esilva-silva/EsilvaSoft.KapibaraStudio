using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class PendingWorkspaceModelProvisioner : ISnapdragonModelProvisioner
{
    public bool LocalizationSet { get; private set; }
    public TaskCompletionSource<string> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource<SnapdragonProvisioningReport> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public CancellationToken Token { get; private set; }

    public void SetLocalization(Func<string, string> localize) => LocalizationSet = true;

    public Task<SnapdragonProvisioningReport> ProvisionAsync(string modelsDirectory, bool retry = false, CancellationToken cancellationToken = default)
    {
        Token = cancellationToken;
        Started.SetResult(modelsDirectory);
        return Result.Task.WaitAsync(cancellationToken);
    }
}
