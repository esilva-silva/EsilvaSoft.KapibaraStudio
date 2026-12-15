using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class WorkspaceStartupOperationsTests
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task ProvisioningStartsAfterLayoutWithoutBlockingAndEndsWithReportOrCancellation(bool disposeWhilePending)
    {
        using var context = new WorkspaceTestContext();
        var directory = SyntheticPaths.Combine("workspace-models", Guid.NewGuid().ToString("N"));
        await context.Repository.SaveSessionAsync(new WorkspaceSession
        {
            Preferences = new WorkspacePreferences { Autocomplete = new AutocompleteSettings { ModelDirectory = directory } }
        });
        var provisioner = new PendingWorkspaceModelProvisioner();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, modelProvisioner: provisioner);
        bool? configuredAtLayout = null;
        vm.LayoutChanged += (_, _) => configuredAtLayout = provisioner.LocalizationSet;

        await vm.InitializeAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(configuredAtLayout, Is.False);
        Assert.That(provisioner.LocalizationSet, Is.True);
        Assert.That(await provisioner.Started.Task.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(directory));
        Assert.That(vm.ModelProvisioning.IsCompleted, Is.False);

        var report = new SnapdragonProvisioningReport(false, []);
        if (disposeWhilePending) vm.Dispose();
        else provisioner.Result.SetResult(report);

        await vm.ModelProvisioning.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(provisioner.Token.IsCancellationRequested, Is.EqualTo(disposeWhilePending));
        if (disposeWhilePending) Assert.That(vm.ModelProvisioningReport, Is.Null);
        else Assert.That(vm.ModelProvisioningReport, Is.SameAs(report));
    }

    [Test]
    public async Task UnreadableSessionSkipsProvisioning()
    {
        using var context = new WorkspaceTestContext();
        var provisioner = new PendingWorkspaceModelProvisioner();
        using var vm = new WorkspaceViewModel(context.Workspace, new FailingSessionRepository { FailLoad = true }, modelProvisioner: provisioner);

        await vm.InitializeAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(provisioner.LocalizationSet, Is.False);
        Assert.That(provisioner.Started.Task.IsCompleted, Is.False);
        Assert.That(vm.ModelProvisioning.IsCompletedSuccessfully, Is.True);
    }
}
