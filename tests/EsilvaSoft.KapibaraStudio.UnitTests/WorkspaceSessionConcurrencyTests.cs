using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class WorkspaceSessionConcurrencyTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);
    private static readonly string[] ConfirmedDrafts = ["local", "profile draft"];

    [Test]
    public async Task UnreadableReloadRejectsQueuedSaveAndKeepsRecoveryWarningAfterEarlierSaveFinishes()
    {
        using var context = new WorkspaceTestContext();
        var sessions = new ControlledSessions(context.Repository);
        using var vm = new WorkspaceViewModel(context.Workspace, sessions, timeProvider: new ManualTimeProvider());
        await vm.InitializeAsync();
        var before = context.Repository.SessionWriteAttempts;
        var first = sessions.Enqueue();
        var tab = vm.ActiveTab!;
        tab.Text = "already submitted";
        var submitted = vm.SaveSessionAsync();
        await first.Entered.Task.WaitAsync(Deadline);
        tab.Text = "queued only";
        var queued = vm.SaveSessionAsync();
        Assert.That(queued.IsCompleted, Is.False);
        string warning;
        try
        {
            context.Repository.SessionReadFailure = new InvalidDataException("synthetic unreadable session");
            await vm.InitializeAsync();
            warning = vm.SessionStatus;
        }
        finally
        {
            context.Repository.SessionReadFailure = null;
            first.Completion.TrySetResult();
        }

        await submitted.WaitAsync(Deadline);
        InvalidOperationException? rejected = null;
        try { await queued.WaitAsync(Deadline); }
        catch (InvalidOperationException ex) { rejected = ex; }
        var saved = await context.Repository.LoadSessionAsync();
        Assert.Multiple(() =>
        {
            Assert.That(warning, Does.Contain("synthetic unreadable session"));
            Assert.That(vm.SessionStatus, Is.EqualTo(warning));
            Assert.That(rejected, Is.Not.Null);
            Assert.That(context.Repository.SessionWriteAttempts, Is.EqualTo(before + 1));
            Assert.That(saved.Tabs.Single().Text, Is.EqualTo("already submitted"));
            Assert.That(vm.ActiveTab!.Text, Is.EqualTo("queued only"));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task QueuedSaveUsesLatestOptOutAndFailureLeavesTheLastConfirmedSessionRecoverable(bool global)
    {
        using var context = new WorkspaceTestContext();
        var sessions = new ControlledSessions(context.Repository);
        using var vm = new WorkspaceViewModel(context.Workspace, sessions, timeProvider: new ManualTimeProvider());
        await vm.InitializeAsync();
        var local = vm.ActiveTab!;
        local.Text = "local";
        local.InputJson = """{"optedIn":true}""";
        local.PersistInput = true;
        vm.NewTabCommand.Execute(null);
        var result = vm.ActiveTab!;
        result.ContainsResultData = true;
        result.Text = "result";
        vm.NewTabCommand.Execute(null);
        var profile = ConnectionProfile.Create("synthetic", "mongodb://synthetic.test");
        vm.BindActiveTab(profile, "sample", "items");
        var connected = vm.ActiveTab!;
        connected.Text = "profile draft";

        var first = sessions.Enqueue();
        var second = sessions.Enqueue();
        var submitted = vm.SaveSessionAsync();
        await first.Entered.Task.WaitAsync(Deadline);
        var queued = vm.SaveSessionAsync();
        Assert.That(second.Entered.Task.IsCompleted, Is.False);
        local.PersistInput = false;
        if (global) vm.RecoverDrafts = false;
        else vm.RecoverActiveProfile = false;
        first.Completion.SetResult();
        await submitted.WaitAsync(Deadline);
        var candidate = await second.Entered.Task.WaitAsync(Deadline);
        var confirmedStatus = vm.SessionStatus;
        second.Completion.SetException(new IOException("synthetic save failure"));
        Assert.ThrowsAsync<IOException>(async () => await queued.WaitAsync(Deadline));
        Assert.That(confirmedStatus, Is.EqualTo(vm.Localization.Resolve("draftsUpdated")));
        Assert.That(vm.SessionStatus, Does.Contain("synthetic save failure"));
        Assert.That(connected.Text, Is.EqualTo("profile draft"));
        Assert.That(candidate.ActiveTabId, Is.Null);
        Assert.That(candidate.Tabs, Has.Length.EqualTo(global ? 0 : 1));
        if (!global)
        {
            Assert.That(candidate.Preferences.ExcludedProfileIds, Does.Contain(profile.Id));
            Assert.That(candidate.Tabs.Single().Id, Is.EqualTo(local.Id));
            Assert.That(candidate.Tabs.Single().InputJson, Is.Null);
        }

        using (var reopened = new WorkspaceViewModel(context.Workspace, context.Repository, timeProvider: new ManualTimeProvider()))
        {
            await reopened.InitializeAsync();
            Assert.That(reopened.Tabs.Select(tab => tab.Text), Is.EqualTo(ConfirmedDrafts));
            Assert.That(reopened.Tabs.Single(tab => tab.Id == local.Id).InputJson, Is.EqualTo(local.InputJson));
            Assert.That(reopened.ActiveTab?.Id, Is.EqualTo(connected.Id));
        }
        await vm.SaveSessionAsync();
        var retried = await context.Repository.LoadSessionAsync();
        Assert.That(retried.Preferences.RecoverDrafts, Is.EqualTo(!global));
        Assert.That(retried.Tabs, Is.EqualTo(candidate.Tabs));
        Assert.That(retried.ActiveTabId, Is.Null);
    }
}
