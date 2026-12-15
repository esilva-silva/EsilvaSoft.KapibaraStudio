using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class LiteDbConnectionProfileRepositoryLifetimeTests
{
    [Test]
    public async Task VersionOneSessionIsSavedAsVersionTwoAndStableAcrossTwoSequentialProviderReopens()
    {
        using var directory = new SyntheticDirectory();
        var path = Path.Combine(directory.Path, "workspace.db");
        var draft = new WorkspaceDraft { Mode = "Texto", Text = "rascunho antigo", IsDirty = true };
        var legacy = new WorkspaceSession { Version = 1, ActiveTabId = draft.Id, Tabs = [draft] };
        using (var seed = new LiteDB.LiteDatabase($"Filename={path};Connection=direct"))
            seed.GetCollection("workspaceSession").Insert(new LiteDB.BsonDocument
                { ["_id"] = "current", ["json"] = JsonSerializer.Serialize(legacy) });

        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(path);
        services.AddSingleton<ISecretStore>(new RecordingSecretStore());
        var registration = services.Single(descriptor => descriptor.ServiceType == typeof(LiteDbConnectionProfileRepository));
        var factory = registration.ImplementationFactory!;
        var initializations = 0;
        var releases = 0;
        services[services.IndexOf(registration)] = ServiceDescriptor.Describe(registration.ServiceType, provider =>
        {
            Interlocked.Increment(ref initializations);
            return factory(provider);
        }, registration.Lifetime);

        string? firstSave = null;
        for (var cycle = 1; cycle <= 3; cycle++)
        {
            IWorkspaceSessionRepository sessions;
            using (var provider = services.BuildServiceProvider())
            {
                sessions = provider.GetRequiredService<IWorkspaceSessionRepository>();
                var owner = provider.GetRequiredService<LiteDbConnectionProfileRepository>();
                await owner.StartupCredentialRecovery;
                using var scope = provider.CreateScope();
                Assert.That(sessions, Is.SameAs(owner));
                Assert.That(scope.ServiceProvider.GetRequiredService<ILearnedSchemaRepository>(), Is.SameAs(owner));
                Assert.That(scope.ServiceProvider.GetRequiredService<IQueryHistoryRepository>(), Is.SameAs(owner));
                Assert.That(initializations, Is.EqualTo(cycle));
                var session = await sessions.LoadSessionAsync();
                Assert.That(session.Version, Is.EqualTo(2));
                Assert.That(session.ActiveTabId, Is.EqualTo(draft.Id));
                Assert.That(session.Tabs.Single(), Is.EqualTo(draft));
                if (cycle == 1) await sessions.SaveSessionAsync(session);
                Assert.Throws<IOException>(() => File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None).Dispose(),
                    "A sonda exclusiva deve detectar o arquivo ainda em uso nesta plataforma.");
            }

            Assert.ThrowsAsync<ObjectDisposedException>(() => sessions.LoadSessionAsync());
            AssertFileReleased(path);
            releases++;
            // Inspect the document only after the provider and the exclusive file probe closed.
            using var inspect = new LiteDB.LiteDatabase($"Filename={path};Connection=direct");
            var raw = inspect.GetCollection("workspaceSession").FindAll().Single()["json"].AsString;
            firstSave ??= raw;
            using var saved = JsonDocument.Parse(raw);
            Assert.That(saved.RootElement.GetProperty("Version").GetInt32(), Is.EqualTo(2));
            Assert.That(raw, Is.EqualTo(firstSave));
        }
        Assert.That(releases, Is.EqualTo(initializations));
    }

    [Test]
    public void DuplicateLegacyProfileNamesFailInitializationAndReleaseTheUnpublishedDatabase()
    {
        using var directory = new SyntheticDirectory();
        var path = Path.Combine(directory.Path, "workspace.db");
        Guid[] ids = [Guid.NewGuid(), Guid.NewGuid()];
        using (var seed = new LiteDB.LiteDatabase($"Filename={path};Connection=direct"))
        {
            foreach (var id in ids)
                seed.GetCollection("connectionProfiles").Insert(new LiteDB.BsonDocument
                    { ["_id"] = id, ["Name"] = "Legado", ["ConnectionString"] = "mongodb://synthetic.test" });
        }

        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(path);
        services.AddSingleton<ISecretStore>(new RecordingSecretStore());
        using (var provider = services.BuildServiceProvider())
        {
            var failure = Assert.Throws<LiteDB.LiteException>(() => provider.GetRequiredService<IConnectionProfileRepository>());
            Assert.That(failure!.ErrorCode, Is.EqualTo(LiteDB.LiteException.INDEX_DUPLICATE_KEY));
        }
        AssertFileReleased(path);
        using var inspect = new LiteDB.LiteDatabase($"Filename={path};Connection=direct");
        var rows = inspect.GetCollection("connectionProfiles").FindAll().ToArray();
        Assert.That(rows.Select(row => row["_id"].AsGuid), Is.EquivalentTo(ids));
        Assert.That(rows.Select(row => row["Name"].AsString), Is.All.EqualTo("Legado"));
    }

    private static void AssertFileReleased(string path)
    {
        using var probe = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
        Assert.That(probe.Length, Is.Positive);
    }

    [Test]
    public async Task DisposingTheContainerClosesEveryResolvedFacetAndTheNextOwnerRecoversTheDraft()
    {
        using var directory = new SyntheticDirectory();
        var services = new ServiceCollection();
        services.AddKapibaraStudioInfrastructure(Path.Combine(directory.Path, "workspace.db"));
        services.AddSingleton<ISecretStore>(new RecordingSecretStore());
        var draft = new WorkspaceDraft { Mode = "Texto", Text = "rascunho de reabertura", IsDirty = true };
        LiteDbConnectionProfileRepository owner;
        IWorkspaceSessionRepository sessions;
        IConnectionProfileRepository profiles;
        IImportCheckpointRepository checkpoints;
        using (var provider = services.BuildServiceProvider())
        {
            owner = provider.GetRequiredService<LiteDbConnectionProfileRepository>();
            await owner.StartupCredentialRecovery;
            using (var scope = provider.CreateScope())
            {
                sessions = scope.ServiceProvider.GetRequiredService<IWorkspaceSessionRepository>();
                profiles = scope.ServiceProvider.GetRequiredService<IConnectionProfileRepository>();
                checkpoints = scope.ServiceProvider.GetRequiredService<IImportCheckpointRepository>();
                Assert.Multiple(() =>
                {
                    Assert.That(sessions, Is.SameAs(owner));
                    Assert.That(profiles, Is.SameAs(owner));
                    Assert.That(checkpoints, Is.SameAs(owner));
                });
            }

            await sessions.SaveSessionAsync(new WorkspaceSession { ActiveTabId = draft.Id, Tabs = [draft] });
        }

        Assert.ThrowsAsync<ObjectDisposedException>(() => profiles.GetAllAsync());
        Assert.ThrowsAsync<ObjectDisposedException>(() => checkpoints.GetPendingAsync());
        Assert.ThrowsAsync<ObjectDisposedException>(() => sessions.LoadSessionAsync());
        Assert.ThrowsAsync<ObjectDisposedException>(() => sessions.SaveSessionAsync(new WorkspaceSession()));

        using var reopened = services.BuildServiceProvider();
        var nextOwner = reopened.GetRequiredService<LiteDbConnectionProfileRepository>();
        await nextOwner.StartupCredentialRecovery;
        var recovered = await reopened.GetRequiredService<IWorkspaceSessionRepository>().LoadSessionAsync();
        Assert.Multiple(() =>
        {
            Assert.That(nextOwner, Is.Not.SameAs(owner));
            Assert.That(recovered.Version, Is.EqualTo(2));
            Assert.That(recovered.ActiveTabId, Is.EqualTo(draft.Id));
            Assert.That(recovered.Tabs.Single(), Is.EqualTo(draft));
        });
    }
}
