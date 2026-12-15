using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class SchemaLearningCoordinatorPolicyTests
{
    [Test]
    public async Task RevokingAndReenablingDropsQueuedWorkWithoutUndoingAnAuthorizedCommit()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var repository = new FakeLearnedSchemaRepository
        {
            OnApply = async (_, token) =>
            {
                entered.TrySetResult();
                await release.Task.WaitAsync(token);
                return new SchemaCommitResult(SchemaCommitOutcome.Applied, 1, null);
            }
        };
        var clock = new SchemaAnalysisClock();
        var committed = new List<LearnedSchemaKey>();
        await using var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(clock), repository, committed: committed.Add);
        var service = new SchemaLearningService(coordinator);
        using var context = new WorkspaceTestContext(schemaLearning: service);
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
        await workspace.InitializeAsync();
        var profile = Guid.NewGuid();
        try
        {
            service.NotifyResultDelivered(CompleteFind(profile, "authorized"), Guid.NewGuid(), 1, 0);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            service.NotifyResultDelivered(CompleteFind(profile, "queued"), Guid.NewGuid(), 1, 0);
            workspace.SchemaLearningEnabled = false;
            service.NotifyResultDelivered(CompleteFind(profile, "disabled"), Guid.NewGuid(), 1, 0, SchemaLearningPolicy.Default);
            Assert.That(coordinator.TryEnqueue(Envelope(SchemaLearningPolicy.Default)), Is.False);
            workspace.SchemaLearningEnabled = true;
            service.NotifyResultDelivered(CompleteFind(profile, "fresh"), Guid.NewGuid(), 1, 0);
        }
        finally { release.TrySetResult(); }
        await coordinator.StopAsync();

        string[] expected = ["authorized", "fresh"];
        Assert.Multiple(() =>
        {
            Assert.That(repository.Applied.Select(delta => delta.Key.Collection), Is.EqualTo(expected));
            Assert.That(committed.Select(key => key.Collection), Is.EqualTo(expected));
            Assert.That(clock.Batches, Is.EqualTo(2));
            Assert.That(coordinator.ProcessedCount, Is.EqualTo(2));
            Assert.That(coordinator.DroppedCount, Is.Zero);
            Assert.That(coordinator.FailedCount, Is.Zero);
        });
    }

    [Test]
    public async Task RevocationDuringAnalysisPreventsCommitEvenAfterReenabling()
    {
        var clock = new SchemaAnalysisClock();
        var repository = new FakeLearnedSchemaRepository();
        await using var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(clock), repository);
        var service = new SchemaLearningService(coordinator);
        clock.OnAnalysis = () =>
        {
            service.SetCollectionEnabled(false);
            service.SetCollectionEnabled(true);
        };
        service.NotifyResultDelivered(CompleteFind(Guid.NewGuid(), "orders"), Guid.NewGuid(), 1, 0);
        await coordinator.StopAsync();
        Assert.Multiple(() =>
        {
            Assert.That(clock.Batches, Is.EqualTo(1));
            Assert.That(repository.ApplyCount, Is.Zero);
            Assert.That(coordinator.ProcessedCount, Is.Zero);
            Assert.That(coordinator.FailedCount, Is.Zero);
        });
    }

    [TestCase("Consulta JSON")]
    [TestCase("Console")]
    public async Task ChangeDuringBeginInvalidatesTheExecutionButTheNextHumanResultIsLearned(string mode)
    {
        var repository = new FakeLearnedSchemaRepository();
        await using var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(TimeProvider.System), repository);
        var service = new SchemaLearningService(coordinator);
        using var context = new WorkspaceTestContext(schemaLearning: service);
        var profile = ConnectionProfile.Create("Dev", "mongodb://synthetic.test") with { SourceGenerationId = Guid.NewGuid() };
        await context.Repository.SaveAsync(profile);
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
        await workspace.InitializeAsync();
        using var tab = new WorkspaceTabViewModel(context.Workspace)
        {
            Profile = profile, Database = "shop", Collection = "orders", Mode = mode, IsConnected = true,
            Text = mode == "Console" ? "db.orders.find({})" : "{}"
        };
        var calls = 0;
        context.Mongo.Handler = (name, _) =>
        {
            if (name != "QueryAsync") throw new NotSupportedException(name);
            return Task.FromResult(new QueryPage([++calls == 1 ? "{\"before\":1}" : "{\"after\":2}"], TimeSpan.Zero, false));
        };
        void ChangeConsent(object? sender, EventArgs args)
        {
            tab.Operations.Changed -= ChangeConsent;
            workspace.SchemaLearningEnabled = false;
            workspace.SchemaLearningEnabled = true;
        }

        tab.Operations.Changed += ChangeConsent;
        try { await tab.ExecuteCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(5)); }
        finally { tab.Operations.Changed -= ChangeConsent; }
        Assert.That(tab.Results, Does.Contain("before"));
        await tab.ExecuteCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(5));
        await coordinator.StopAsync();
        Assert.Multiple(() =>
        {
            Assert.That(tab.Results, Does.Contain("after"));
            Assert.That(calls, Is.EqualTo(2));
            Assert.That(repository.Applied.Single().Fields.Single().Path.Segments.Single(), Is.EqualTo("after"));
            Assert.That(repository.Applied.Single().Context.ObservedGenerationId, Is.EqualTo(profile.SourceGenerationId));
        });
    }

    [Test]
    public async Task LegacyDefaultAndRevocationSurviveSaveFailureAndReopenIndependentlyOfSamplingAndServing()
    {
        var profile = Guid.NewGuid();
        var repository = new FakeLearnedSchemaRepository();
        var committed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(TimeProvider.System), repository,
            committed: _ => committed.TrySetResult());
        var service = new SchemaLearningService(coordinator);
        using var context = new WorkspaceTestContext(schemaLearning: service);
        var serving = new LearnedSchemaOptOut(new AutocompleteService());
        using (var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, learnedSchemaOptOut: serving))
        {
            Assert.That(service.CaptureConsent(), Is.Null);
            await workspace.InitializeAsync();
            Assert.That(workspace.SchemaLearningEnabled, Is.True);
            await workspace.SetLearnedSchemaExcludedAsync(profile, true);
            service.NotifyResultDelivered(CompleteFind(profile, "allowed"), Guid.NewGuid(), 1, 0);
            await committed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await workspace.SetSchemaSamplingAllowedAsync(profile, true);
            workspace.SchemaLearningEnabled = false;
            context.Repository.SessionWriteFailure = new IOException("disco indisponível");
            Assert.ThrowsAsync<IOException>(() => workspace.SaveSessionAsync());
            Assert.That(workspace.SessionStatus, Does.Contain("disco indisponível"));
            service.NotifyResultDelivered(CompleteFind(profile, "failedSave"), Guid.NewGuid(), 1, 0);
            context.Repository.SessionWriteFailure = null;
            await workspace.SaveSessionAsync();
        }
        using var restored = new WorkspaceViewModel(context.Workspace, context.Repository, learnedSchemaOptOut: serving);
        await restored.InitializeAsync();
        Assert.That(restored.CanChangeSchemaLearning, Is.True);
        Assert.That(restored.SchemaLearningEnabled, Is.False);
        Assert.That(restored.Metadata.SchemaSamplingProfiles, Does.Contain(profile));
        Assert.That(serving.IsServingAllowed(profile), Is.False);
        await restored.SetLearnedSchemaExcludedAsync(profile, false);
        Assert.That(serving.IsServingAllowed(profile), Is.True);
        service.NotifyResultDelivered(CompleteFind(profile, "restored"), Guid.NewGuid(), 1, 0);
        await coordinator.StopAsync();
        Assert.That(repository.Applied.Single().Key.Collection, Is.EqualTo("allowed"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task UnreadableSessionBlocksCollectionAndSavingUntilSuccessfulRestore(bool previouslyLoaded)
    {
        var repository = new FakeLearnedSchemaRepository();
        await using var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(TimeProvider.System), repository);
        var service = new SchemaLearningService(coordinator);
        using var context = new WorkspaceTestContext(schemaLearning: service);
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
        if (previouslyLoaded)
        {
            await workspace.InitializeAsync();
            Assert.That(service.CaptureConsent(), Is.Not.Null);
        }
        var attempts = context.Repository.SessionWriteAttempts;
        context.Repository.SessionReadFailure = new InvalidDataException("snapshot ilegível");
        await workspace.InitializeAsync();
        workspace.SchemaLearningEnabled = true;
        Assert.That(workspace.CanChangeSchemaLearning, Is.False);
        Assert.That(workspace.SchemaLearningEnabled, Is.False);
        Assert.That(service.CaptureConsent(), Is.Null);
        Assert.ThrowsAsync<InvalidOperationException>(() => workspace.SaveSessionAsync());
        Assert.That(context.Repository.SessionWriteAttempts, Is.EqualTo(attempts));
        context.Repository.SessionReadFailure = null;
        await workspace.InitializeAsync();
        Assert.That(workspace.CanChangeSchemaLearning, Is.True);
        Assert.That(service.CaptureConsent(), Is.Not.Null);
    }

    [Test]
    public async Task DeliveryUsesTheCapturedOriginAndAnExplicitDenialDoesNotEraseEarlierLearning()
    {
        var repository = new FakeLearnedSchemaRepository();
        var committed = new List<LearnedSchemaKey>();
        await using var coordinator = new SchemaLearningCoordinator(
            new BackgroundSchemaAnalyzer(TimeProvider.System), repository, committed: committed.Add);
        var service = new SchemaLearningService(coordinator);
        var profile = Guid.NewGuid();
        var generation = Guid.NewGuid();
        var execution = Guid.NewGuid();
        var result = CompleteFind(profile, "orders");

        service.NotifyResultDelivered(result, execution, 1, 0, observedGenerationId: generation);
        service.NotifyResultDelivered(result, Guid.NewGuid(), 1, 0, SchemaLearningPolicy.Disabled);
        await coordinator.StopAsync();

        Assert.That(repository.Applied, Has.Count.EqualTo(1));
        var delta = repository.Applied.Single();
        Assert.Multiple(() =>
        {
            Assert.That(delta.Key, Is.EqualTo(LearnedSchemaKey.Create(profile, "shop", "orders")));
            Assert.That(delta.Context.ExecutionId, Is.EqualTo(execution));
            Assert.That(delta.Context.ObservedGenerationId, Is.EqualTo(generation));
            Assert.That(delta.Fields.Single().Path.Segments.Single(), Is.EqualTo("name"));
            Assert.That(committed.Single(), Is.EqualTo(delta.Key));
            Assert.That(repository.Removed, Is.Empty);
            Assert.That(repository.RemovedDatabases, Is.Empty);
            Assert.That(coordinator.ProcessedCount, Is.EqualTo(1));
            Assert.That(coordinator.FailedCount, Is.Zero);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task DirectEnqueueCannotBypassCollectionDenial(bool persistenceEnabled)
    {
        var repository = new FakeLearnedSchemaRepository();
        await using var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(TimeProvider.System), repository);

        var accepted = coordinator.TryEnqueue(Envelope(new SchemaLearningPolicy(false, persistenceEnabled)));
        await coordinator.StopAsync();

        Assert.Multiple(() =>
        {
            Assert.That(accepted, Is.False);
            Assert.That(repository.ApplyCount, Is.Zero);
            Assert.That(coordinator.ProcessedCount, Is.Zero);
            Assert.That(coordinator.FailedCount, Is.Zero);
            Assert.That(coordinator.DroppedCount, Is.Zero);
        });
    }

    private static StructuredResultSet CompleteFind(Guid profile, string collection) =>
        StructuredResultSet.FromDocuments(1, new ResultOrigin("Consulta", profile, null, "shop", collection),
            ["{\"name\":\"synthetic-marker\"}"], false, ResultCompleteness.Complete, "find");

    [Test]
    public async Task TransientPolicyNeverCallsTheDurableRepository()
    {
        var repository = new FakeLearnedSchemaRepository();
        var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(TimeProvider.System), repository);
        try
        {
            Assert.That(coordinator.TryEnqueue(Envelope(SchemaLearningPolicy.TransientOnly)), Is.True);
            Assert.That(await WaitUntilAsync(() => coordinator.ProcessedCount == 1), Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(repository.ApplyCount, Is.Zero);
                Assert.That(coordinator.NotPersistedCount, Is.EqualTo(1));
                Assert.That(coordinator.FailedCount, Is.Zero);
            });
        }
        finally { await coordinator.StopAsync(); }
    }

    [Test]
    public async Task TypedNotPersistedCommitIsCountedAsFailureInsteadOfProcessed()
    {
        var repository = new FakeLearnedSchemaRepository
        {
            OnApply = (_, _) => Task.FromResult(new SchemaCommitResult(SchemaCommitOutcome.NotPersisted, 0, "armazenamento indisponível"))
        };
        var coordinator = new SchemaLearningCoordinator(new BackgroundSchemaAnalyzer(TimeProvider.System), repository);
        try
        {
            Assert.That(coordinator.TryEnqueue(Envelope(SchemaLearningPolicy.Default)), Is.True);
            Assert.That(await WaitUntilAsync(() => coordinator.FailedCount == 1), Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(repository.ApplyCount, Is.EqualTo(1));
                Assert.That(coordinator.ProcessedCount, Is.Zero);
                Assert.That(coordinator.NotPersistedCount, Is.Zero);
            });
        }
        finally { await coordinator.StopAsync(); }
    }

    private static SchemaLearningEnvelope Envelope(SchemaLearningPolicy policy) => SchemaLearningEnvelope.Create(
        LearnedSchemaKey.Create(Guid.Parse("b5854160-7f27-4f48-bf7d-6bf36de98c28"), "shop", "orders"),
        SchemaLearningBatchContext.ForNewBatch(Guid.NewGuid(), 1, 0), policy, "find", ["{\"name\":\"Ana\"}"]);

    private static async Task<bool> WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (condition()) return true;
            await Task.Delay(10);
        }
        return false;
    }
}
