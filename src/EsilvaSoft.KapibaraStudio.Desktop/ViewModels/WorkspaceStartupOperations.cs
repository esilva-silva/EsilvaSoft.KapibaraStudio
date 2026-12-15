using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Owns the independent lifetimes of the two background operations started during workspace restoration.
/// The host retains ownership of the services.
/// </summary>
internal sealed class WorkspaceStartupOperations(
    IApplicationOperationService operations,
    IConnectionProfileCredentialStatusProvider? credentialStatus,
    ISnapdragonModelProvisioner? modelProvisioner) : IDisposable
{
    private readonly CancellationTokenSource _credentialCheckLifetime = new();
    private readonly CancellationTokenSource _modelProvisioningLifetime = new();
    private bool _modelProvisioningStarted;
    private bool _disposed;

    internal async Task ReportCredentialRecoveryAsync(Action<int> publishCount)
    {
        if (credentialStatus is not { } status || _disposed)
        {
            return;
        }

        var localization = LocalizationViewModel.Current;
        using var operation = operations.Begin(localization.Resolve("credentialRecoveryChecking"), ApplicationOperationPriority.Low,
            canCancel: true, _credentialCheckLifetime.Token);
        try
        {
            var count = await status.CountPendingCredentialRecoveryAsync(operation.Token);
            publishCount(Math.Max(0, count));
            operation.Complete(count > 0 ? ApplicationOperationStatus.Warning : ApplicationOperationStatus.Success,
                count > 0 ? localization.Format("credentialRecoveryPending", count) : localization.Resolve("credentialRecoveryNone"));
        }
        catch (OperationCanceledException) when (operation.Token.IsCancellationRequested)
        {
            operation.Complete(ApplicationOperationStatus.Cancelled, localization.Resolve("credentialRecoveryCancelled"));
        }
        catch (Exception)
        {
            // The repository message may describe paths or storage internals; only a fixed sentence is shown.
            operation.Complete(ApplicationOperationStatus.Error, localization.Resolve("credentialRecoveryFailed"));
        }
    }

    internal Task? StartModelProvisioning(Func<string> captureDirectory, Action<SnapdragonProvisioningReport> publishReport)
    {
        if (_modelProvisioningStarted || modelProvisioner is null || _disposed) return null;
        _modelProvisioningStarted = true;
        modelProvisioner.SetLocalization(LocalizationViewModel.Current.Resolve);
        var directory = captureDirectory();
        var token = _modelProvisioningLifetime.Token;
        return Task.Run(async () =>
        {
            try
            {
                var report = await modelProvisioner.ProvisionAsync(directory, cancellationToken: token).ConfigureAwait(false);
                publishReport(report);
            }
            catch (OperationCanceledException) { /* The operation coordinator already exposes cancellation. */ }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested || _disposed) return;
                using var operation = operations.Begin(LocalizationViewModel.Current.Format("snapdragonProvisioning", directory), ApplicationOperationPriority.Low, false);
                operation.Complete(ApplicationOperationStatus.Error, LocalizationViewModel.Current.Format("modelNotDownloaded", ex.Message));
            }
        }, CancellationToken.None);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _modelProvisioningLifetime.Cancel();
        _modelProvisioningLifetime.Dispose();
        _credentialCheckLifetime.Cancel();
        _credentialCheckLifetime.Dispose();
    }
}
