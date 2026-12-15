using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class SecureConnectionProfileSaveTests
{
    [TestCase("denied")]
    [TestCase("readback")]
    [TestCase("duplicate")]
    [TestCase("deferred")]
    public async Task FailedRotationPreservesThePublishedCredentialAcrossRecovery(string failure)
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        const string previous = "synthetic-previous";
        const string replacement = "synthetic-replacement";
        var source = ConnectionProfile.Create("Principal", $"mongodb://u:{previous}@fixture.test/db");
        var other = ConnectionProfile.Create("Ocupado", "mongodb://other.test/db");
        var deferred = failure == "deferred";
        var collision = failure is "duplicate" or "deferred";
        ConnectionProfile published;
        ConnectionProfile unchanged;
        using (var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store))
        {
            await owner.SaveAsync(source);
            await owner.SaveAsync(other);
            var profiles = await owner.GetAllAsync();
            published = profiles.Single(item => item.Id == source.Id);
            unchanged = profiles.Single(item => item.Id == other.Id);
            Assert.That(published.SecretReference, Is.Not.Null);
            Assert.That(published.SourceGenerationId, Is.Not.Null);

            store.DenySet = failure == "denied";
            store.WrongReadback = failure == "readback";
            store.DenyDelete = deferred;
            var readbacks = 0;
            store.AfterGet = () => { readbacks++; return Task.CompletedTask; };
            var attempted = published with
            {
                Name = collision ? other.Name : source.Name,
                ConnectionString = $"mongodb://u:{replacement}@fixture.test/db"
            };
            var error = Assert.CatchAsync(() => owner.SaveAsync(attempted))!;
            if (failure == "duplicate")
                Assert.That((error as LiteDB.LiteException)?.ErrorCode, Is.EqualTo(LiteDB.LiteException.INDEX_DUPLICATE_KEY));
            else
                Assert.That(error, Is.TypeOf<InvalidOperationException>());
            if (deferred) Assert.That(error.Message, Does.Contain("limpeza"));
            Assert.That(error.ToString().Contains(replacement, StringComparison.Ordinal), Is.False);
            Assert.That(readbacks, Is.EqualTo(store.DenySet ? 0 : 1));
            Assert.That(await owner.CountPendingCredentialRecoveryAsync(), Is.EqualTo(deferred ? 1 : 0));
            Assert.That(store.Count, Is.EqualTo(deferred ? 2 : 1));
            Assert.That(store.Values[published.SecretReference!] == source.ConnectionString, Is.True);
            if (deferred) Assert.That(store.Values.ContainsValue(attempted.ConnectionString), Is.True);
            Assert.That(await owner.FindCollectionsContainingAsync([previous, replacement]), Is.Empty);
            Assert.That(await owner.GetAllAsync(), Is.EquivalentTo(new[] { published, unchanged }));
        }

        store.AfterGet = null;
        store.DenySet = store.DenyDelete = store.WrongReadback = false;
        using var reopened = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        Assert.That(await reopened.RecoverPendingProfileCredentialWriteAsync(source.Id), Is.EqualTo(deferred));
        Assert.That(await reopened.RecoverPendingProfileCredentialWriteAsync(source.Id), Is.False);
        Assert.That(await reopened.CountPendingCredentialRecoveryAsync(), Is.Zero);
        Assert.That(await reopened.GetAllAsync(), Is.EquivalentTo(new[] { published, unchanged }));
        Assert.That(store.Values.Keys.Single(), Is.EqualTo(published.SecretReference));
        Assert.That(store.Values[published.SecretReference!] == source.ConnectionString, Is.True);
        Assert.That(await reopened.FindCollectionsContainingAsync([previous, replacement]), Is.Empty);
    }

    [Test]
    public async Task CancelledCleanupDuringRotationRetryKeepsTheJournalAndHidesTheStoreMessage()
    {
        using var fixture = new Fixture();
        var store = new FakeStore();
        using var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        var original = ConnectionProfile.Create("Principal", "mongodb://u:synthetic-previous@fixture.test/db");
        await owner.SaveAsync(original);
        var published = (await owner.GetAllAsync()).Single();
        const string marker = "synthetic-retry";
        var rotation = published with { ConnectionString = $"mongodb://u:{marker}@fixture.test/db" };
        store.FailReadOnce = store.FailDeleteOnce = true;
        Assert.ThrowsAsync<InvalidOperationException>(() => owner.SaveAsync(rotation));
        Assert.That(await owner.CountPendingCredentialRecoveryAsync(), Is.EqualTo(1));
        var pending = store.Values.Keys.Single(reference => reference != published.SecretReference);

        using var cancellation = new CancellationTokenSource();
        store.BeforeDeleteAsync = () =>
        {
            cancellation.Cancel();
            throw new OperationCanceledException(marker, cancellation.Token);
        };
        var error = Assert.CatchAsync<OperationCanceledException>(() => owner.SaveAsync(rotation, cancellation.Token))!;
        Assert.That(error.CancellationToken, Is.EqualTo(cancellation.Token));
        Assert.That((await owner.GetAllAsync()).Single(), Is.EqualTo(published));
        Assert.That(await owner.CountPendingCredentialRecoveryAsync(), Is.EqualTo(1));
        Assert.That(store.Values.Count, Is.EqualTo(2));
        Assert.That(store.Values[published.SecretReference!] == original.ConnectionString, Is.True);
        Assert.That(store.Values[pending] == rotation.ConnectionString, Is.True);
        Assert.That(await owner.FindCollectionsContainingAsync(["synthetic-previous", marker]), Is.Empty);

        store.BeforeDeleteAsync = null;
        await owner.SaveAsync(rotation);
        var updated = (await owner.GetAllAsync()).Single();
        Assert.That(updated.SecretReference, Is.Not.Null.And.Not.EqualTo(pending).And.Not.EqualTo(published.SecretReference));
        Assert.That(store.Values.Keys.Single(), Is.EqualTo(updated.SecretReference));
        Assert.That(store.Values[updated.SecretReference!] == rotation.ConnectionString, Is.True);
        Assert.That(await owner.CountPendingCredentialRecoveryAsync(), Is.Zero);
        Assert.That(error.ToString().Contains(marker, StringComparison.Ordinal), Is.False,
            "A limpeza iniciada pelo salvamento não pode propagar o diagnóstico do adaptador.");
    }

    [TestCase("write")]
    [TestCase("readback")]
    public async Task CancelledRotationPreservesCallerTokenWithoutExposingTheStoreMessage(string stage)
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        using var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        var original = ConnectionProfile.Create("Principal", "mongodb://u:synthetic-previous@fixture.test/db");
        await owner.SaveAsync(original);
        var published = (await owner.GetAllAsync()).Single();
        using var cancellation = new CancellationTokenSource();
        const string marker = "synthetic-cancelled";
        Task Cancel()
        {
            cancellation.Cancel();
            throw new OperationCanceledException(marker, cancellation.Token);
        }
        if (stage == "write") store.AfterSet = Cancel;
        else store.AfterGet = Cancel;

        var error = Assert.CatchAsync<OperationCanceledException>(() => owner.SaveAsync(
            published with { ConnectionString = $"mongodb://u:{marker}@fixture.test/db" }, cancellation.Token))!;
        Assert.That(error.CancellationToken, Is.EqualTo(cancellation.Token));
        Assert.That(await owner.CountPendingCredentialRecoveryAsync(), Is.Zero);
        Assert.That((await owner.GetAllAsync()).Single(), Is.EqualTo(published));
        Assert.That(store.Values.Keys.Single(), Is.EqualTo(published.SecretReference));
        Assert.That(store.Values[published.SecretReference!] == original.ConnectionString, Is.True);
        Assert.That(await owner.FindCollectionsContainingAsync(["synthetic-previous", marker]), Is.Empty);
        Assert.That(error.ToString().Contains(marker, StringComparison.Ordinal), Is.False,
            "O diagnóstico de cancelamento não pode repassar o conteúdo do adaptador.");
    }

    [Test]
    public async Task LiteralPasswordIsStoredOnlyInOsStoreAndRoundTripsAsReference()
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        var source = ConnectionProfile.Create("P", "mongodb://user:p%40ss@host/db?authSource=admin");
        using (var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store))
        {
            await owner.SaveAsync(source);
            var saved = (await owner.GetAllAsync()).Single();
            Assert.Multiple(() =>
            {
                Assert.That(saved.ConnectionString, Is.EqualTo("mongodb://user@host/db?authSource=admin"));
                Assert.That(saved.SecretReference, Is.Not.Null);
                Assert.That(store.Values[saved.SecretReference!], Is.EqualTo(source.ConnectionString));
            });
        }
        using (var reopened = new LiteDbConnectionProfileRepository(fixture.PathName, store))
            Assert.That((await reopened.GetAllAsync()).Single().ConnectionString, Does.Not.Contain("p%40ss"));
        Assert.That(Encoding.UTF8.GetString(File.ReadAllBytes(fixture.PathName)), Does.Not.Contain("p%40ss"));
    }

    [Test]
    public async Task FailedOrUnverifiableStoreLeavesProfileUnchanged()
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        using var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        var original = ConnectionProfile.Create("P", "mongodb://host/db");
        await owner.SaveAsync(original);
        store.DenySet = true;
        Assert.That(async () => await owner.SaveAsync(original with { ConnectionString = "mongodb://u:canary@host/db" }),
            Throws.TypeOf<InvalidOperationException>());
        store.DenySet = false;
        store.WrongReadback = true;
        Assert.That(async () => await owner.SaveAsync(original with { ConnectionString = "mongodb://u:canary@host/db" }),
            Throws.TypeOf<InvalidOperationException>());
        Assert.That((await owner.GetAllAsync()).Single().ConnectionString, Is.EqualTo(original.ConnectionString));
        Assert.That(store.Values, Is.Empty);
    }

    [Test]
    public async Task ProfileEditorKeepsDraftVisibleWhenStoreFails()
    {
        var store = new InMemoryProfileSecretStore { DenySet = true };
        using var context = new WorkspaceTestContext(profileSecrets: store);
        var model = new MainWindowViewModel(context.Workspace, autoLoadCollections: false)
        {
            NewProfileName = "P", NewProfileConnectionString = "mongodb://host/db",
            NewProfileUsername = "user", NewProfilePassword = "canary"
        };
        model.IsProfileEditorVisible = true;
        await model.SaveProfileCommand.ExecuteAsync(null);
        Assert.Multiple(() =>
        {
            Assert.That(model.IsProfileEditorVisible, Is.True);
            Assert.That(model.NewProfilePassword, Is.EqualTo("canary"));
            Assert.That(model.StatusMessage, Does.Contain("perfil não salvo").And.Not.Contain("canary"));
            Assert.That(store.Values, Is.Empty);
        });
        Assert.That(await context.Repository.GetAllAsync(), Is.Empty);
    }

    [Test]
    public async Task ExistingProtectedProfileCannotSilentlyLosePasswordWhenUriChanges()
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        using var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        var original = ConnectionProfile.Create("P", "mongodb://u:old@host/db");
        await owner.SaveAsync(original);
        var loaded = (await owner.GetAllAsync()).Single();
        Assert.That(async () => await owner.SaveAsync(loaded with
        {
            ConnectionString = "mongodb://u@other/db", SecretReference = null
        }), Throws.TypeOf<InvalidOperationException>());
        Assert.That((await owner.GetAllAsync()).Single().SecretReference, Is.EqualTo(loaded.SecretReference));
    }

    [Test]
    public async Task EditAndDuplicateReuseReferenceButPasswordReplacementRotatesIt()
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        using var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        var source = ConnectionProfile.Create("P", "mongodb://u:old@host/db");
        await owner.SaveAsync(source);
        var saved = (await owner.GetAllAsync()).Single();
        await owner.SaveAsync(saved with { Name = "Renamed" });
        var renamed = (await owner.GetAllAsync()).Single();
        Assert.That(renamed.SecretReference, Is.EqualTo(saved.SecretReference));
        Assert.That(renamed.SourceGenerationId, Is.EqualTo(saved.SourceGenerationId));
        var duplicate = renamed.Duplicate("Copy");
        await owner.SaveAsync(duplicate);
        Assert.That((await owner.GetAllAsync()).Single(p => p.Id == duplicate.Id).SecretReference,
            Is.EqualTo(saved.SecretReference));
        await owner.SaveAsync(renamed with { ConnectionString = "mongodb://u:new@host/db" });
        var replaced = (await owner.GetAllAsync()).Single(p => p.Id == saved.Id);
        Assert.Multiple(() =>
        {
            Assert.That(replaced.SecretReference, Is.Not.EqualTo(saved.SecretReference));
            Assert.That(replaced.SourceGenerationId, Is.Not.EqualTo(saved.SourceGenerationId));
            Assert.That(replaced.ConnectionString, Is.EqualTo("mongodb://u@host/db"));
            Assert.That(store.Values[saved.SecretReference!], Is.EqualTo(source.ConnectionString));
            Assert.That(store.Values[replaced.SecretReference!], Is.EqualTo("mongodb://u:new@host/db"));
        });
    }

    [TestCase("mongodb://u:pass@host/db?authMechanismProperties=AWS_SESSION_TOKEN:secret")]
    [TestCase("mongodb://u:pass@host/db?tlsCertificateKeyFilePassword=secret")]
    [TestCase("mongodb://u:pass/word@host/db")]
    [TestCase("mongodb://u:plain${ENV.get('P')}@host/db")]
    [TestCase("mongodb://u:${MONGODB_PASSWORD}literal}@host/db")]
    public async Task AmbiguousOrSecretQueryUriIsRejectedBeforePersistence(string uri)
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        using var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        Assert.That(async () => await owner.SaveAsync(ConnectionProfile.Create("P", uri)),
            Throws.TypeOf<ArgumentException>());
        Assert.That(await owner.GetAllAsync(), Is.Empty);
        Assert.That(store.Values, Is.Empty);
    }

    [Test]
    public async Task ConcurrentChangePreventsCommittingOldCredentialAndCleansNewReference()
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        using var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        var profile = ConnectionProfile.Create("P", "mongodb://host/db");
        await owner.SaveAsync(profile);
        store.AfterSet = () => owner.SaveAsync(profile with { Name = "Changed" });
        Assert.That(async () => await owner.SaveAsync(profile with { ConnectionString = "mongodb://u:secret@host/db" }),
            Throws.TypeOf<InvalidOperationException>());
        Assert.That((await owner.GetAllAsync()).Single().Name, Is.EqualTo("Changed"));
        Assert.That(store.Values, Is.Empty);
    }

    [Test]
    public async Task FailedCleanupSurvivesRestartAndRetiredReferenceCannotBeReused()
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore { WrongReadback = true, DenyDelete = true };
        var source = ConnectionProfile.Create("P", "mongodb://u:secret@host/db");
        SecretReference pending;
        using (var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store))
        {
            var error = Assert.ThrowsAsync<InvalidOperationException>(async () => await owner.SaveAsync(source));
            Assert.That(error!.Message, Does.Contain("limpeza").And.Not.Contain("secret"));
            pending = store.Values.Keys.Single();
            Assert.That(await owner.GetAllAsync(), Is.Empty);
        }
        store.DenyDelete = false;
        store.WrongReadback = false;
        using var reopened = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        Assert.That(await reopened.RecoverPendingProfileCredentialWriteAsync(source.Id), Is.True);
        Assert.That(store.Values, Is.Empty);
        store.Values[pending] = source.ConnectionString;
        Assert.That(async () => await reopened.SaveAsync(source with
        {
            ConnectionString = "mongodb://u@host/db", SecretReference = pending
        }), Throws.TypeOf<InvalidOperationException>());
        Assert.That(await reopened.GetAllAsync(), Is.Empty);
    }

    [Test]
    public async Task ReplacedUnsharedSecretHasDurableCleanupAfterStoreFailure()
    {
        using var fixture = new Fixture();
        var store = new InMemoryProfileSecretStore();
        var source = ConnectionProfile.Create("P", "mongodb://u:old@host/db");
        SecretReference oldReference;
        using (var owner = new LiteDbConnectionProfileRepository(fixture.PathName, store))
        {
            await owner.SaveAsync(source);
            var saved = (await owner.GetAllAsync()).Single();
            oldReference = saved.SecretReference!;
            store.DenyDelete = true;
            await owner.SaveAsync(saved with { ConnectionString = "mongodb://u:new@host/db" });
            Assert.That(store.Values.ContainsKey(oldReference), Is.True);
            Assert.That(await owner.HasPendingCredentialCleanupAsync(source.Id), Is.True);
        }
        store.DenyDelete = false;
        using var reopened = new LiteDbConnectionProfileRepository(fixture.PathName, store);
        Assert.That(await reopened.RecoverPendingProfileCredentialCleanupAsync(oldReference), Is.True);
        Assert.That(store.Values.ContainsKey(oldReference), Is.False);
        Assert.That(await reopened.HasPendingCredentialCleanupAsync(source.Id), Is.False);
        Assert.That((await reopened.GetAllAsync()).Single().SecretReference, Is.Not.EqualTo(oldReference));
    }

    [Test]
    public async Task EditorReportsSavedProfileAndPendingOldCredentialCleanup()
    {
        var store = new InMemoryProfileSecretStore();
        using var context = new WorkspaceTestContext(profileSecrets: store);
        var model = new MainWindowViewModel(context.Workspace, autoLoadCollections: false);
        var initial = ConnectionProfile.Create("P", "mongodb://u:old@host/db");
        await context.Repository.SaveAsync(initial);
        await model.LoadProfilesCommand.ExecuteAsync(null);
        model.SelectedProfile = model.Profiles.Single();
        model.EditSelectedProfileCommand.Execute(null);
        model.NewProfileUsername = "u";
        model.NewProfilePassword = "new";
        store.DenyDelete = true;
        await model.SaveProfileCommand.ExecuteAsync(null);
        Assert.Multiple(() =>
        {
            Assert.That(model.StatusMessage, Does.Contain("salva").And.Contain("limpeza"));
            Assert.That(model.IsProfileEditorVisible, Is.False);
            Assert.That(model.SelectedProfile?.ConnectionString, Is.EqualTo("mongodb://u@host/db"));
        });
        Assert.That(await context.Repository.HasPendingCredentialCleanupAsync(initial.Id), Is.True);
    }
}
