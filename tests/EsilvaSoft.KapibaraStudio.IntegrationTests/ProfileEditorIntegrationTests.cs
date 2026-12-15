using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("Integration")]
public sealed class ProfileEditorIntegrationTests
{
    [Test]
    public async Task ConnectionFormPersistsDirectPasswordWithReservedCharacters()
    {
        var store = new InMemoryProfileSecretStore();
        using var context = new WorkspaceTestContext(profileSecrets: store);
        var model = new MainWindowViewModel(context.Workspace, autoLoadCollections: false)
        {
            NewProfileName = "Direta", NewProfileConnectionString = "mongodb://server/database",
            NewProfileUsername = "user", NewProfilePassword = "p@ss:/?#%"
        };
        await model.SaveProfileCommand.ExecuteAsync(null);
        var profile = (await context.Repository.GetAllAsync()).Single();
        Assert.Multiple(() =>
        {
            Assert.That(profile.ConnectionString, Is.EqualTo("mongodb://user@server/database"));
            Assert.That(profile.SecretReference, Is.Not.Null);
            Assert.That(new MongoUrl(store.Values[profile.SecretReference!]).Password, Is.EqualTo("p@ss:/?#%"));
            Assert.That(model.SelectedProfile?.ConnectionString, Is.EqualTo(profile.ConnectionString));
        });
    }

    [Test]
    public async Task EscapeDiscardsTheUnsubmittedProfileEditWithoutInterruptingTheOwnersQuery()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            var deadline = TimeSpan.FromSeconds(5);
            var store = new InMemoryProfileSecretStore();
            using var context = new WorkspaceTestContext(profileSecrets: store);
            var profileId = ConnectionProfile.Create("Fixture", "mongodb://fixture.test");
            await context.Repository.SaveAsync(profileId);
            var profile = (await context.Repository.GetAllAsync()).Single();
            using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
            var window = new MainWindow { DataContext = workspace, Width = 1366, Height = 768 };
            var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
            var run = Task.CompletedTask;
            ConnectionsWindow? modal = null;
            window.Show();
            try
            {
                await window.InitializationTask.WaitAsync(deadline);
                var tab = workspace.ActiveTab!;
                tab.Profile = profile;
                tab.Database = "fixture_db";
                tab.Collection = "items";
                tab.Mode = "Consulta JSON";
                tab.Text = "{}";
                tab.IsConnected = true;
                var originalHandler = context.Mongo.Handler!;
                var queries = 0;
                context.Mongo.Handler = (method, arguments) =>
                {
                    if (method != nameof(IMongoWorkspaceService.QueryAsync)) return originalHandler(method, arguments);
                    Interlocked.Increment(ref queries);
                    var token = (CancellationToken)arguments[2]!;
                    entered.SetResult(token);
                    return release.Task.WaitAsync(token);
                };
                run = tab.ExecuteCommand.ExecuteAsync(null);
                var queryToken = await entered.Task.WaitAsync(deadline);

                var invoker = window.FindControl<Button>("ConnectionsButton")!;
                invoker.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                modal = window.OwnedWindows.OfType<ConnectionsWindow>().Single();
                var form = (ConnectionsViewModel)modal.DataContext!;
                await AgentChatWait.UntilAsync(() => form.Choices.Any(choice => choice.Profile.Id == profile.Id));
                form.SelectedChoice = form.Choices.Single(choice => choice.Profile.Id == profile.Id);
                form.Editor.EditSelectedProfileCommand.Execute(null);
                Assert.That(form.Editor.ProfileEditorSourceId, Is.EqualTo(profile.Id));
                form.Editor.NewProfileName = "unsaved synthetic name";
                form.Editor.NewProfileConnectionString = "mongodb://never-published.test";

                modal.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
                await window.ConnectionDialogTask.WaitAsync(deadline);
                Dispatcher.UIThread.RunJobs();
                Assert.Multiple(() =>
                {
                    Assert.That(window.OwnedWindows.OfType<ConnectionsWindow>(), Is.Empty);
                    Assert.That(window.FocusManager!.GetFocusedElement(), Is.SameAs(invoker));
                    Assert.That(workspace.ActiveTab, Is.SameAs(tab));
                    Assert.That((tab.Profile, tab.Database, tab.Collection), Is.EqualTo((profile, "fixture_db", "items")));
                    Assert.That(tab.IsRunning, Is.True);
                    Assert.That(queryToken.IsCancellationRequested, Is.False);
                    Assert.That(queries, Is.EqualTo(1));
                    Assert.That(store.Values, Is.Empty);
                });
                Assert.That((await context.Repository.GetAllAsync()).Single(), Is.EqualTo(profile));
                release.SetResult(new QueryPage(["""{"result":"owner-query"}"""], TimeSpan.Zero, false));
                await run.WaitAsync(deadline);
                Assert.That(tab.Results, Does.Contain("owner-query"));
            }
            finally
            {
                release.TrySetCanceled();
                if (modal?.IsVisible == true) modal.Close();
                window.Close();
                await run.WaitAsync(deadline);
            }
        }, CancellationToken.None);
    }
}
