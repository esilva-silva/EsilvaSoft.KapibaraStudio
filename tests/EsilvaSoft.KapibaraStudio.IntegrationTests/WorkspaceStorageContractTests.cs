using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using BsonDocument = LiteDB.BsonDocument;
using LiteDatabase = LiteDB.LiteDatabase;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class WorkspaceStorageContractTests
{
    [Test]
    public async Task OldWorkspaceProfilesRemainReadableAfterSessionMigration()
    {
        using var context = new WorkspaceTestContext();
        var profile = ConnectionProfile.Create("Original", "mongodb://localhost");
        await context.Repository.SaveAsync(profile);
        Assert.That((await context.Repository.LoadSessionAsync()).Tabs, Is.Empty);
        await context.Repository.SaveSessionAsync(new WorkspaceSession { Preferences = new() { Theme = "Escuro", CodeFontSize = 18 } });
        var reloaded = (await context.Repository.GetAllAsync()).Single();
        Assert.That(reloaded.SourceGenerationId, Is.Not.Null);
        Assert.That(reloaded, Is.EqualTo(profile with { SourceGenerationId = reloaded.SourceGenerationId }));
        var preferences = (await context.Repository.LoadSessionAsync()).Preferences;
        Assert.That(preferences.Theme, Is.EqualTo("Escuro"));
        Assert.That(preferences.CodeFontSize, Is.EqualTo(18));
    }

    [Test]
    public async Task PersistencePolicyFiltersExcludedProfilesAndCanRemoveAllDrafts()
    {
        using var context = new WorkspaceTestContext();
        var excluded = Guid.NewGuid(); var retained = Guid.NewGuid();
        var session = new WorkspaceSession { Preferences = new() { ExcludedProfileIds = [excluded] }, Tabs = [new() { ProfileId = excluded, Text = "omit" }, new() { ProfileId = retained, Text = "keep" }] };
        await context.Repository.SaveSessionAsync(session);
        Assert.That((await context.Repository.LoadSessionAsync()).Tabs.Select(t => t.Text), Is.EqualTo(Enumerable.Repeat("keep", 1)));
        await context.Repository.SaveSessionAsync(session with { Preferences = new() { RecoverDrafts = false } });
        Assert.That((await context.Repository.LoadSessionAsync()).Tabs, Is.Empty);
    }

    [TestCase(1)]
    [TestCase(2)]
    public async Task UnreadableSessionRejectsWritesAndRecoversLastValidDraftAfterRestart(int version)
    {
        using var context = new WorkspaceTestContext();
        var directory = Directory.CreateTempSubdirectory("kapibara-session-recovery-");
        var path = Path.Combine(directory.FullName, "workspace.db");
        var draft = new WorkspaceDraft { Mode = "Texto", Text = "// rascunho persistido", InputJson = "{\"optIn\":42}", IsDirty = true };
        var original = JsonSerializer.Serialize(new WorkspaceSession { Version = version, ActiveTabId = draft.Id, Tabs = [draft] });
        var unreadable = original[..^1];

        try
        {
            SeedUnreadableSession(path, original, unreadable);

            using (var repository = new LiteDbConnectionProfileRepository(path))
            {
                var sessions = new CountingWorkspaceSessionRepository(repository);
                var clock = new ManualTimeProvider();
                using var workspace = new WorkspaceViewModel(context.Workspace, sessions, timeProvider: clock);
                await workspace.InitializeAsync();
                Assert.That(workspace.SessionStatus, Does.Contain("Não foi possível recuperar"));
                const string unsavedText = "// rascunho somente em memória";
                workspace.ActiveTab!.Text = unsavedText;
                clock.Advance(TimeSpan.FromSeconds(1));
                Assert.ThrowsAsync<InvalidOperationException>(() => workspace.SaveSessionAsync());
                Assert.That(sessions.SaveAttempts, Is.Zero);

                var saveEmpty = sessions.SaveSessionAsync(new WorkspaceSession());
                var saveEdited = sessions.SaveSessionAsync(new WorkspaceSession { Tabs = [draft with { Text = unsavedText }] });
                Assert.CatchAsync<JsonException>(() => saveEmpty);
                Assert.CatchAsync<JsonException>(() => saveEdited);
                Assert.That(sessions.SaveAttempts, Is.EqualTo(2));
            }

            RestoreValidSession(path, original, unreadable);

            using var reopened = new LiteDbConnectionProfileRepository(path);
            var restartedSessions = new CountingWorkspaceSessionRepository(reopened);
            using var restarted = new WorkspaceViewModel(context.Workspace, restartedSessions, timeProvider: new ManualTimeProvider());
            await restarted.InitializeAsync();
            Assert.Multiple(() =>
            {
                Assert.That(restarted.Tabs, Has.Count.EqualTo(1));
                Assert.That(restarted.ActiveTab?.Id, Is.EqualTo(draft.Id));
                Assert.That(restarted.ActiveTab?.Text, Is.EqualTo(draft.Text));
                Assert.That(restarted.ActiveTab?.InputJson, Is.EqualTo(draft.InputJson));
            });

            restarted.CodeFontSize = 18;
            await restarted.SaveSessionAsync();
            Assert.That(restartedSessions.SaveAttempts, Is.EqualTo(1));
            var persisted = await reopened.LoadSessionAsync();
            Assert.That(persisted.Version, Is.EqualTo(2));
            Assert.That(persisted.Preferences.CodeFontSize, Is.EqualTo(18));
            Assert.That(persisted.Tabs.Single().Text, Is.EqualTo(draft.Text));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static void SeedUnreadableSession(string path, string original, string unreadable)
    {
        using var database = new LiteDatabase($"Filename={path};Connection=direct");
        var sessions = database.GetCollection("workspaceSession");
        sessions.Insert(new BsonDocument { ["_id"] = "current", ["json"] = original });
        sessions.Update(new BsonDocument { ["_id"] = "current", ["json"] = unreadable });
    }

    private static void RestoreValidSession(string path, string original, string unreadable)
    {
        using var database = new LiteDatabase($"Filename={path};Connection=direct");
        var sessions = database.GetCollection("workspaceSession");
        Assert.That(sessions.FindById("current")?["json"].AsString, Is.EqualTo(unreadable));
        sessions.Update(new BsonDocument { ["_id"] = "current", ["json"] = original });
    }

}
