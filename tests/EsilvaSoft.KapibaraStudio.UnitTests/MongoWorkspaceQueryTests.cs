using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class MongoWorkspaceQueryTests
{
    [Test]
    public async Task ExplicitQueryPreservesTargetOptionsAndExtendedJsonAcrossThePort()
    {
        using var context = new WorkspaceTestContext();
        var profile = ConnectionProfile.Create("Leitura", "mongodb://fixture.test/default", isReadOnly: true)
            with { TargetHost = "node.fixture.test:27017" };
        const string filter = """{"id":{"$binary":{"base64":"ABEiM0RVZneImaq7zN3u/w==","subType":"04"}}}""";
        const string document = """{"_id":{"$binary":{"base64":"MyIRAFVEd2aImaq7zN3u/w==","subType":"03"}},"n":{"$numberLong":"9007199254740993"}}""";
        var query = new MongoQuery("catalogo", "itens", filter, ProjectionJson: """{"n":1}""",
            SortJson: """{"n":-1}""", Limit: 1, Skip: 5, HintJson: """{"n":-1}""",
            MaxTimeMs: 7000, Comment: "consulta explícita", BatchSize: 1, CollationJson: """{"locale":"simple"}""");
        var calls = 0;
        context.Mongo.Handler = (method, args) =>
        {
            calls++;
            Assert.That(method, Is.EqualTo(nameof(IMongoWorkspaceService.QueryAsync)));
            Assert.That(args[0], Is.EqualTo(profile));
            Assert.That(args[1], Is.EqualTo(query));
            return Task.FromResult(new QueryPage([document], TimeSpan.FromMilliseconds(12), true));
        };

        var page = await context.Workspace.QueryAsync(profile, query);

        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(page.Documents.Single(), Is.EqualTo(document));
            Assert.That(page.Duration, Is.EqualTo(TimeSpan.FromMilliseconds(12)));
            Assert.That(page.IsTruncated, Is.True);
        });
    }

    [Test]
    public async Task CallerCancellationReachesThePendingQuery()
    {
        using var context = new WorkspaceTestContext();
        using var caller = new CancellationTokenSource();
        var profile = ConnectionProfile.Create("Leitura", "mongodb://fixture.test");
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = new TaskCompletionSource<QueryPage>(TaskCreationOptions.RunContinuationsAsynchronously);
        context.Mongo.Handler = (method, args) =>
        {
            Assert.That(method, Is.EqualTo(nameof(IMongoWorkspaceService.QueryAsync)));
            var token = (CancellationToken)args[2]!;
            var read = pending.Task.WaitAsync(token);
            started.SetResult(token);
            return read;
        };

        var timeout = TimeSpan.FromSeconds(5);
        var request = context.Workspace.QueryAsync(profile, new MongoQuery("catalogo", "itens"), caller.Token);
        try
        {
            var received = await started.Task.WaitAsync(timeout);
            Assert.That(received.IsCancellationRequested, Is.False);
            Assert.That(request.IsCompleted, Is.False);
            await caller.CancelAsync();

            Assert.That(received.IsCancellationRequested, Is.True);
            Assert.CatchAsync<OperationCanceledException>(() => request.WaitAsync(timeout));
        }
        finally
        {
            pending.TrySetCanceled();
        }
    }
}
