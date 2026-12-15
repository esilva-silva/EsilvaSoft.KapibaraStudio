using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, Category("Unit")]
public sealed class ConsoleWorkspaceTestsSessionContract
{
    [Test]
    public async Task HumanExecutionPassesTheCapturedDestinationAndLimitsToItsSession()
    {
        using var repository = new MemoryWorkspaceRepository();
        using var callerCancellation = new CancellationTokenSource();
        var archived = ConnectionProfile.Create("Destino anterior", "mongodb://previous.test");
        var primary = archived with { Name = "Destino solicitado", ConnectionString = "mongodb://selected.test" };
        var secondary = ConnectionProfile.Create("Outra conexão", "mongodb://secondary.test");
        await repository.SaveAsync(archived, callerCancellation.Token);
        await repository.SaveAsync(secondary, callerCancellation.Token);

        var deadline = TimeSpan.FromSeconds(10);
        var sessions = new CapturingConsoleSessionFactory(deadline);
        IConsoleRuntime runtime = new ConsoleRuntime(repository, repository, new SessionConnectionSecretStore(), sessions, repository, repository);
        Func<string, string> localize = static key => key;
        runtime.SetLocalization(localize);
        const int limit = 7;
        const int timeout = 20_000;
        const string document = """{"_id":{"$numberLong":"9223372036854775807"},"label":"capturado"}""";
        var request = new ConsoleRequest(primary, "audit", "db.events.find({}).limit(99)", DocumentLimit: limit, TimeoutMs: timeout);
        var execution = runtime.ExecuteAsync(request, static (_, _) => Task.FromResult(false), callerCancellation.Token);
        ConsoleExecutionResult result;
        try
        {
            var (operation, token) = await sessions.Session.Started.Task.WaitAsync(deadline);
            var (profiles, documentLimit, timeoutMs) = sessions.Creation!.Value;
            using var arguments = JsonDocument.Parse(operation.ArgumentsJson);
            Assert.Multiple(() =>
            {
                Assert.That(sessions.Localize, Is.SameAs(localize));
                Assert.That(profiles, Is.EquivalentTo(new[] { primary, secondary }));
                Assert.That((documentLimit, timeoutMs), Is.EqualTo((limit, timeout)));
                Assert.That((operation.ProfileId, operation.Database, operation.Collection, operation.Method),
                    Is.EqualTo((primary.Id, "audit", "events", "find")));
                Assert.That(arguments.RootElement[2].GetProperty("limit").GetInt32(), Is.EqualTo(limit));
                Assert.That(token.CanBeCanceled, Is.True);
                Assert.That(token.IsCancellationRequested, Is.False);
                Assert.That(token, Is.Not.EqualTo(callerCancellation.Token));
                Assert.That(sessions.Session.DisposeCount, Is.Zero);
            });
            sessions.Session.Reply.SetResult("{\"value\":[" + document + "],\"truncated\":false}");
            result = await execution.WaitAsync(deadline);
        }
        finally
        {
            sessions.Session.Reply.TrySetCanceled();
            await execution.WaitAsync(deadline);
        }

        Assert.That(result.Error, Is.Null);
        var returned = result.Results.Single();
        Assert.Multiple(() =>
        {
            Assert.That((returned.ProfileId, returned.Database, returned.Collection), Is.EqualTo(((Guid?)primary.Id, "audit", "events")));
            Assert.That(returned.SourceProfile, Is.EqualTo(primary));
            Assert.That(returned.Documents, Is.EqualTo(new[] { document }));
            Assert.That(sessions.Session.DisposeCount, Is.EqualTo(1));
        });
    }
}
