using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AgentRuntimeTests
{
    [Test]
    public async Task SessionsHaveOpaqueIdsAndIndependentTurns()
    {
        var provider = new RuntimeTestFakeProvider();
        await using var runtime = new AgentRuntime([provider]);
        var sessionA = await runtime.StartSessionAsync(new("fake"), CancellationToken.None);
        var sessionB = await runtime.StartSessionAsync(new("fake"), CancellationToken.None);
        Assert.That(sessionA, Is.Not.EqualTo(sessionB));
        Assert.That(sessionA.IsValid, Is.True);

        var turnA = AgentTurnId.New();
        var turnB = AgentTurnId.New();
        var eventsA = ConsumeAsync(runtime.RunTurnAsync(sessionA, Request(turnA), CancellationToken.None));
        var eventsB = ConsumeAsync(runtime.RunTurnAsync(sessionB, Request(turnB), CancellationToken.None));
        await Task.WhenAll(provider.Sessions.Select(session => session.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3))));

        var busy = Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await ConsumeAsync(runtime.RunTurnAsync(sessionA, Request(AgentTurnId.New()), CancellationToken.None)));
        Assert.That(busy!.Code, Is.EqualTo("SessionBusy"));

        await runtime.CancelTurnAsync(sessionA, turnA, CancellationToken.None);
        var completedA = await eventsA.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(completedA.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Cancelled));
        Assert.That(eventsB.IsCompleted, Is.False);

        provider.Sessions[1].Release.TrySetResult();
        var completedB = await eventsB.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(completedB.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Completed));
        Assert.That(completedB.Select(item => item.Sequence), Is.Ordered.Ascending);
        Assert.That(completedB.Select(item => item.Sequence).Distinct().Count(), Is.EqualTo(completedB.Count));
        Assert.That(completedB.Count(item => item.Kind == AgentEventKind.TaskCompleted), Is.EqualTo(1));
    }

    [Test]
    public async Task DuplicateTurnAndInvalidIdsFailExplicitly()
    {
        var provider = new RuntimeTestFakeProvider();
        await using var runtime = new AgentRuntime([provider]);
        var session = await runtime.StartSessionAsync(new("fake"), CancellationToken.None);
        var turn = AgentTurnId.New();
        var first = ConsumeAsync(runtime.RunTurnAsync(session, Request(turn), CancellationToken.None));
        await provider.Sessions[0].Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        provider.Sessions[0].Release.TrySetResult();
        await first.WaitAsync(TimeSpan.FromSeconds(3));

        var duplicate = Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await ConsumeAsync(runtime.RunTurnAsync(session, Request(turn), CancellationToken.None)));
        Assert.That(duplicate!.Code, Is.EqualTo("DuplicateTurnId"));

        var invalid = Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await ConsumeAsync(runtime.RunTurnAsync(new AgentSessionId("bad"), Request(AgentTurnId.New()), CancellationToken.None)));
        Assert.That(invalid!.Code, Is.EqualTo("InvalidSessionId"));
        Assert.That(Assert.Throws<AgentRuntimeException>(() => new AgentRuntime([provider, provider]))!.Code,
            Is.EqualTo("DuplicateProviderId"));
    }

    [Test]
    public async Task ProviderFailureProducesOnlySanitizedError()
    {
        var provider = new RuntimeTestFakeProvider { Fail = true };
        await using var runtime = new AgentRuntime([provider]);
        var session = await runtime.StartSessionAsync(new("fake"), CancellationToken.None);
        var events = await ConsumeAsync(runtime.RunTurnAsync(session, Request(AgentTurnId.New()), CancellationToken.None));

        Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Failed));
        var error = events.Single(item => item.Kind == AgentEventKind.AgentError);
        Assert.That(error.ErrorCode, Is.EqualTo("ProviderFailure"));
        Assert.That(string.Join('|', events.Select(item => item.Text)), Does.Not.Contain("SECRET_CONNECTION_URI"));

        provider.Sessions[0].FailNext = false;
        provider.Sessions[0].Release.TrySetResult();
        var recovery = await ConsumeAsync(runtime.RunTurnAsync(session, Request(AgentTurnId.New()), CancellationToken.None));
        Assert.That(recovery.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Completed));
    }

    [Test]
    public async Task ToolRequestWithoutTrustedPrincipalFailsClosed()
    {
        var provider = new RuntimeTestFakeProvider { EmitToolRequest = true };
        await using var runtime = new AgentRuntime([provider]);
        var session = await runtime.StartSessionAsync(new("fake"), CancellationToken.None);
        var events = await ConsumeAsync(runtime.RunTurnAsync(session, Request(AgentTurnId.New()), CancellationToken.None));

        Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Failed));
        Assert.That(events.Single(item => item.Kind == AgentEventKind.AgentError).ErrorCode,
            Is.EqualTo("ProviderProtocolViolation"));
        Assert.That(events, Has.None.Matches<AgentEvent>(item => item.Kind == AgentEventKind.ToolRequested));
    }

    [Test]
    public async Task CloseSessionCancelsActiveTurnAndRemovesSession()
    {
        var provider = new RuntimeTestFakeProvider();
        await using var runtime = new AgentRuntime([provider]);
        var session = await runtime.StartSessionAsync(new("fake"), CancellationToken.None);
        var eventsTask = ConsumeAsync(runtime.RunTurnAsync(session, Request(AgentTurnId.New()), CancellationToken.None));
        await provider.Sessions[0].Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));

        await runtime.CloseSessionAsync(session, CancellationToken.None);
        var events = await eventsTask.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Cancelled));
        Assert.That(provider.Sessions[0].Disposed, Is.True);
        var missing = Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await ConsumeAsync(runtime.RunTurnAsync(session, Request(AgentTurnId.New()), CancellationToken.None)));
        Assert.That(missing!.Code, Is.EqualTo("UnknownSession"));
    }

    [Test]
    public async Task NativeChatTurnScopeIsRegisteredBeforeProviderAndRemovedAfterTurnEnds()
    {
        var scopes = new AgentNativeChatTurnScopeRegistry();
        var sessionKey = Guid.Empty;
        var observed = new TaskCompletionSource<AgentNativeChatTurnScope?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async IAsyncEnumerable<AgentProviderEvent> HoldScope(ScriptedAgentSession _, AgentTurnRequest request,
            [EnumeratorCancellation] CancellationToken __)
        {
            observed.TrySetResult(scopes.Find(sessionKey, Guid.ParseExact(request.TurnId.Value, "N")));
            await release.Task;
            yield break;
        }
        var provider = new ScriptedAgentProvider("fake") { Script = HoldScope };
        await using var runtime = new AgentRuntime([provider], nativeChatTurnScopes: scopes);
        var session = await runtime.StartSessionAsync(new("fake"), CancellationToken.None);
        sessionKey = Guid.ParseExact(session.Value, "N");
        var turn = AgentTurnId.New();
        var request = Request(turn) with
        {
            Plan = new AgentTurnPlan(AgentOperationMode.Agent, [], [], [], [AgentToolRegistry.GetWorkspaceContextToolName],
                AgentProposalHandling.Disabled, false, AgentConfirmationCategories.WorkspaceContextRead),
            Permissions = new AgentProviderPermissions
            {
                ProviderId = "fake",
                DataSending = new AgentDataSendingPermissions { TabMetadata = true }
            },
            ConversationId = Guid.NewGuid(),
            WorkspaceContext = new AgentWorkspaceContext(DateTimeOffset.UtcNow, "synthetic")
        };

        var run = ConsumeAsync(runtime.RunTurnAsync(session, request, CancellationToken.None));
        var active = await observed.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(active, Is.Not.Null);
        Assert.That(active!.WorkspaceContext?.WorkspaceFolder, Is.EqualTo("synthetic"));
        Assert.That(active.ActiveFileAttachmentResolved, Is.False,
            "The runtime scope records the exact attachments sent in this turn; the default request has no active-file attachment.");
        release.TrySetResult();
        await run.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(scopes.Find(sessionKey, Guid.ParseExact(turn.Value, "N")), Is.Null);
    }

    [Test]
    public async Task NativeSessionDeletionIsForwardedAndIdentifiersAreValidated()
    {
        var provider = new RuntimeTestFakeProvider();
        await using var runtime = new AgentRuntime([provider]);

        await runtime.DeleteProviderSessionAsync("fake", "native-session", CancellationToken.None);
        Assert.That(provider.DeletedProviderSessionIds, Has.Count.EqualTo(1));
        Assert.That(provider.DeletedProviderSessionIds[0], Is.EqualTo("native-session"));

        var invalid = Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.DeleteProviderSessionAsync("fake", "bad\nidentifier", CancellationToken.None));
        Assert.That(invalid!.Code, Is.EqualTo("InvalidProviderSessionId"));
    }

    [Test]
    public async Task StuckProviderCancellationReturnsUnknownAndDefersDisposalUntilStreamStops()
    {
        var provider = new RuntimeTestNonCooperativeProvider();
        await using var runtime = new AgentRuntime([provider]);
        var session = await runtime.StartSessionAsync(new("stuck"), CancellationToken.None);
        var turn = AgentTurnId.New();
        var eventsTask = ConsumeAsync(runtime.RunTurnAsync(session, Request(turn), CancellationToken.None));
        await provider.Session.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));

        var cancellation = Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.CancelTurnAsync(session, turn, CancellationToken.None));
        Assert.That(cancellation!.Code, Is.EqualTo("CancellationUnconfirmed"));
        var events = await eventsTask.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.OutcomeUnknown));
        Assert.That(provider.Session.DisposeCount, Is.Zero);

        provider.Session.ReleaseMove.TrySetResult();
        provider.Session.ReleaseCancel.TrySetResult();
        await provider.Session.Disposed.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(provider.Session.DisposeCount, Is.EqualTo(1));
    }

    [Test]
    public async Task StuckEnumeratorDisposalCannotRaceProviderDisposal()
    {
        var provider = new RuntimeTestStuckDisposalProvider();
        await using var runtime = new AgentRuntime([provider]);
        var session = await runtime.StartSessionAsync(new("stuck-dispose"), CancellationToken.None);
        var events = await ConsumeAsync(runtime.RunTurnAsync(session, Request(AgentTurnId.New()), CancellationToken.None))
            .WaitAsync(TimeSpan.FromSeconds(7));

        Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.OutcomeUnknown));
        Assert.That(provider.Session.DisposeCount, Is.Zero);
        provider.Session.ReleaseEnumerator.TrySetResult();
        await provider.Session.Disposed.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(provider.Session.DisposeCount, Is.EqualTo(1));
    }

    [Test]
    public async Task StuckProviderDisposalReturnsWithoutRepeatingDisposal()
    {
        var provider = new RuntimeTestStuckSessionDisposalProvider();
        await using var runtime = new AgentRuntime([provider]);
        var session = await runtime.StartSessionAsync(new("stuck-session-dispose"), CancellationToken.None);

        var closing = Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.CloseSessionAsync(session, CancellationToken.None));
        Assert.That(closing!.Code, Is.EqualTo("SessionShutdownUnconfirmed"));
        Assert.That(provider.Session.DisposeCount, Is.EqualTo(1));
        provider.Session.ReleaseDisposal.TrySetResult();
        await provider.Session.Disposed.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(provider.Session.DisposeCount, Is.EqualTo(1));
    }

    private static AgentTurnRequest Request(AgentTurnId id) => new(id, "hello", "tab-1", 1);

    private static async Task<List<AgentEvent>> ConsumeAsync(IAsyncEnumerable<AgentEvent> stream)
    {
        var events = new List<AgentEvent>();
        await foreach (var item in stream)
        {
            events.Add(item);
        }

        return events;
    }
















}
