using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class WorkspaceTabHistoryTests
{
    [Test]
    public async Task ProfileChangeDiscardsPendingHistoryAndNextLoadRespectsOptOut()
    {
        var repository = new ControlledConsoleHistory();
        using var context = new WorkspaceTestContext(repository);
        using var tab = new WorkspaceTabViewModel(context.Workspace);
        var a = ConnectionProfile.Create("A", "mongodb://a.test");
        var b = ConnectionProfile.Create("B", "mongodb://b.test");
        var oldEntry = Entry(a, "antigo");
        var newEntry = Entry(b, "novo");
        repository.Later = [newEntry];
        var query = new MongoQuery("db", "items");
        var saved = SavedQuery.Create("salva", b.Id, query, false);
        await context.Workspace.SaveSavedQueryAsync(saved);
        await context.Workspace.SaveQueryHistoryAsync(QueryHistoryEntry.Create(b.Id, query));
        await context.Workspace.SaveScriptHistoryAsync(ScriptHistoryEntry.Create(SyntheticPaths.Combine("history-test.js")));

        tab.Profile = a;
        var pending = tab.LoadHistoryCommand.ExecuteAsync(null);
        await repository.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        tab.Profile = b;
        tab.HistoryEnabled = false;
        tab.ScriptHistoryEnabled = false;
        repository.First.SetResult([oldEntry]);
        await pending;
        Assert.That(tab.ConsoleHistory, Is.Empty);
        Assert.That(tab.LocalizedConsoleHistory, Is.Empty);
        Assert.That(tab.History, Is.Empty);
        Assert.That(tab.SavedQueries, Is.Empty);
        Assert.That(tab.ScriptHistory, Is.Empty);

        await tab.LoadHistoryCommand.ExecuteAsync(null);
        Assert.That(tab.ConsoleHistory, Is.EqualTo(new[] { newEntry }));
        Assert.That(tab.LocalizedConsoleHistory.Single().Entry, Is.SameAs(newEntry));
        Assert.That(tab.SavedQueries.Select(item => item.Id), Is.EqualTo(new[] { saved.Id }));
        Assert.That(tab.History, Is.Empty);
        Assert.That(tab.ScriptHistory, Is.Empty);
    }

    private static ConsoleHistoryEntry Entry(ConnectionProfile profile, string script) =>
        new(1, Guid.NewGuid(), DateTimeOffset.UtcNow, profile.Id, profile.Name, "db", "", script, 0, "ok", []);
}
