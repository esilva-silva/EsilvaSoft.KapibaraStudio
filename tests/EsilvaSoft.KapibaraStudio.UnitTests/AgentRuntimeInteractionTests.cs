using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AgentRuntimeInteractionTests
{
    [Test]
    public async Task ResultAndHumanDecisionUnblockStreamWithoutHoldingSessionLock()
    {
        var provider = new AgentRuntimeInteractionTestInteractiveProvider();
        var authority = new FakeAuthority();
        await using var runtime = new AgentRuntime([provider], authority);
        var session = await runtime.StartSessionAsync(new("interactive"), CancellationToken.None);
        var turn = AgentTurnId.New();
        authority.Bind(session, turn, provider.Session.CallId, provider.Session.ApprovalId);
        var toolSeen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var approvalSeen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stream = ConsumeAsync(runtime.RunTurnAsync(session, Request(turn), CancellationToken.None), item =>
        {
            if (item.Kind == AgentEventKind.ToolRequested) toolSeen.TrySetResult();
            if (item.Kind == AgentEventKind.ApprovalRequested) approvalSeen.TrySetResult();
        });
        await toolSeen.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(stream.IsCompleted, Is.False);

        var otherSession = await runtime.StartSessionAsync(new("interactive"), CancellationToken.None);
        var crossSession = new AgentToolResult(otherSession, turn, provider.Session.CallId, AgentToolResultStatus.Succeeded);
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.SubmitToolResultAsync(crossSession, CancellationToken.None))!.Code, Is.EqualTo("UnknownToolCall"));
        var wrongCall = new AgentToolResult(session, turn, AgentToolCallId.New(), AgentToolResultStatus.Succeeded);
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.SubmitToolResultAsync(wrongCall, CancellationToken.None))!.Code, Is.EqualTo("UnknownToolCall"));
        var result = new AgentToolResult(session, turn, provider.Session.CallId, AgentToolResultStatus.Succeeded, "safe");
        await runtime.SubmitToolResultAsync(result, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3));
        await approvalSeen.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(provider.Session.ReceivedResult, Is.EqualTo(result));

        var wrongTurn = new AgentApprovalDecision(session, AgentTurnId.New(), provider.Session.ApprovalId,
            AgentApprovalOutcome.Granted);
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.DecideApprovalAsync(wrongTurn, CancellationToken.None))!.Code, Is.EqualTo("UnknownApproval"));
        var decision = new AgentApprovalDecision(session, turn, provider.Session.ApprovalId, AgentApprovalOutcome.Granted);
        await runtime.DecideApprovalAsync(decision, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3));
        var events = await stream.WaitAsync(TimeSpan.FromSeconds(3));

        Assert.That(provider.Session.ReceivedDecision, Is.EqualTo(decision));
        Assert.That(events.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Completed));
        Assert.That(events.Count(item => item.Kind == AgentEventKind.ToolRequested), Is.EqualTo(1));
        Assert.That(events.Count(item => item.Kind == AgentEventKind.ApprovalRequested), Is.EqualTo(1));
        Assert.That(events.Select(item => item.Sequence), Is.Ordered.Ascending);
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.SubmitToolResultAsync(result, CancellationToken.None))!.Code, Is.EqualTo("UnknownToolCall"));
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.DecideApprovalAsync(decision, CancellationToken.None))!.Code, Is.EqualTo("UnknownApproval"));
    }

    [Test]
    public async Task UntrustedResultAndModelApprovalCannotReachProvider()
    {
        var provider = new AgentRuntimeInteractionTestInteractiveProvider();
        var authority = new FakeAuthority { AcceptToolResult = false };
        await using var runtime = new AgentRuntime([provider], authority);
        var session = await runtime.StartSessionAsync(new("interactive"), CancellationToken.None);
        var turn = AgentTurnId.New();
        authority.Bind(session, turn, provider.Session.CallId, provider.Session.ApprovalId);
        var toolSeen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stream = ConsumeAsync(runtime.RunTurnAsync(session, Request(turn), CancellationToken.None), item =>
        {
            if (item.Kind == AgentEventKind.ToolRequested) toolSeen.TrySetResult();
        });
        await toolSeen.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var result = new AgentToolResult(session, turn, provider.Session.CallId, AgentToolResultStatus.Succeeded);
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.SubmitToolResultAsync(result, CancellationToken.None))!.Code, Is.EqualTo("UntrustedToolResult"));
        Assert.That(provider.Session.ReceivedResult, Is.Null);
        // A rejected result reached nobody, so the call stays answerable instead of being consumed by a forgery.
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.SubmitToolResultAsync(result, CancellationToken.None))!.Code, Is.EqualTo("UntrustedToolResult"));
        Assert.That(provider.Session.ReceivedResult, Is.Null);
        await runtime.CancelTurnAsync(session, turn, CancellationToken.None);
        await stream.WaitAsync(TimeSpan.FromSeconds(3));

        var spoofProvider = new AgentRuntimeInteractionTestInteractiveProvider { SpoofApproval = true };
        await using var spoofRuntime = new AgentRuntime([spoofProvider], new FakeAuthority());
        var spoofSession = await spoofRuntime.StartSessionAsync(new("interactive"), CancellationToken.None);
        var spoofEvents = await ConsumeAsync(spoofRuntime.RunTurnAsync(spoofSession, Request(AgentTurnId.New()),
            CancellationToken.None));
        Assert.That(spoofEvents.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Failed));
        Assert.That(spoofEvents.Single(item => item.Kind == AgentEventKind.AgentError).ErrorCode,
            Is.EqualTo("ProviderProtocolViolation"));
        Assert.That(spoofEvents, Has.None.Matches<AgentEvent>(item => item.Kind == AgentEventKind.ApprovalGranted));
    }

    [Test]
    public async Task SpoofedHumanDecisionIsRejectedWithoutConsumingTheApproval()
    {
        var provider = new AgentRuntimeInteractionTestInteractiveProvider();
        var authority = new FakeAuthority { AcceptApprovalDecision = false };
        await using var runtime = new AgentRuntime([provider], authority);
        var session = await runtime.StartSessionAsync(new("interactive"), CancellationToken.None);
        var turn = AgentTurnId.New();
        authority.Bind(session, turn, provider.Session.CallId, provider.Session.ApprovalId);
        var approvalSeen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var stream = ConsumeAsync(runtime.RunTurnAsync(session, Request(turn), CancellationToken.None), item =>
        {
            if (item.Kind == AgentEventKind.ApprovalRequested) approvalSeen.TrySetResult();
        });
        await provider.Session.ToolRequestEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        await runtime.SubmitToolResultAsync(
            new AgentToolResult(session, turn, provider.Session.CallId, AgentToolResultStatus.Succeeded),
            CancellationToken.None);
        await approvalSeen.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var decision = new AgentApprovalDecision(session, turn, provider.Session.ApprovalId, AgentApprovalOutcome.Granted);
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.DecideApprovalAsync(decision, CancellationToken.None))!.Code,
            Is.EqualTo("UntrustedApprovalDecision"));
        Assert.That(provider.Session.ReceivedDecision, Is.Null);
        Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
            await runtime.DecideApprovalAsync(decision, CancellationToken.None))!.Code,
            Is.EqualTo("UntrustedApprovalDecision"));
        Assert.That(provider.Session.ReceivedDecision, Is.Null);
        await runtime.CancelTurnAsync(session, turn, CancellationToken.None);
        await stream.WaitAsync(TimeSpan.FromSeconds(3));
    }

    [Test]
    public async Task CancelKeepsConcurrentSessionsWithTheSameTurnAndProviderMessageIdsIsolated()
    {
        var turn = AgentTurnId.New();
        var providerMessage = AgentMessageId.New();
        var firstDelta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondDelta = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeout = TimeSpan.FromSeconds(5);
        var provider = new ScriptedAgentProvider("scripted") { Script = (_, request, token) => Reply(request, token) };
        await using var runtime = new AgentRuntime([provider]);
        var firstSession = await runtime.StartSessionAsync(new("scripted"), CancellationToken.None);
        var secondSession = await runtime.StartSessionAsync(new("scripted"), CancellationToken.None);

        var firstStream = ConsumeAsync(runtime.RunTurnAsync(firstSession,
            Request(turn) with { UserMessage = "first" }, CancellationToken.None), item =>
        {
            if (item.Kind == AgentEventKind.MessageDelta)
                firstDelta.TrySetResult();
        });
        var secondStream = ConsumeAsync(runtime.RunTurnAsync(secondSession,
            Request(turn) with { UserMessage = "second" }, CancellationToken.None), item =>
        {
            if (item.Kind == AgentEventKind.MessageDelta)
                secondDelta.TrySetResult();
        });

        List<AgentEvent> firstEvents;
        try
        {
            await Task.WhenAll(firstDelta.Task, secondDelta.Task).WaitAsync(timeout);
            await runtime.CancelTurnAsync(firstSession, turn, CancellationToken.None).WaitAsync(timeout);
            firstEvents = await firstStream.WaitAsync(timeout);
            Assert.That(secondStream.IsCompleted, Is.False);
        }
        finally
        {
            release.TrySetResult();
        }

        var secondEvents = await secondStream.WaitAsync(timeout);
        var firstMessage = firstEvents.Single(item => item.Kind == AgentEventKind.MessageStarted).MessageId;
        var secondMessage = secondEvents.Single(item => item.Kind == AgentEventKind.MessageStarted).MessageId;
        Assert.Multiple(() =>
        {
            Assert.That(firstEvents.All(item => item.SessionId == firstSession && item.TurnId == turn), Is.True);
            Assert.That(secondEvents.All(item => item.SessionId == secondSession && item.TurnId == turn), Is.True);
            Assert.That(firstMessage, Is.Not.Null.And.Not.EqualTo(providerMessage));
            Assert.That(secondMessage, Is.Not.Null.And.Not.EqualTo(providerMessage).And.Not.EqualTo(firstMessage));
            Assert.That(firstEvents.Where(item => item.Kind == AgentEventKind.MessageDelta).Select(item => (item.MessageId, item.Text)),
                Is.EqualTo(new[] { (firstMessage, "first start") }));
            Assert.That(secondEvents.Where(item => item.Kind == AgentEventKind.MessageDelta).Select(item => (item.MessageId, item.Text)),
                Is.EqualTo(new[] { (secondMessage, "second start"), (secondMessage, "second end") }));
            Assert.That(firstEvents.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Cancelled));
            Assert.That(secondEvents.Last().Outcome, Is.EqualTo(AgentTurnOutcome.Completed));
            Assert.That(provider.Sessions.First().Cancels, Is.EqualTo(new[] { turn }));
            Assert.That(provider.Sessions.Last().Cancels, Is.Empty);
        });

        async IAsyncEnumerable<AgentProviderEvent> Reply(AgentTurnRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return new(AgentEventKind.MessageStarted, MessageId: providerMessage);
            yield return new(AgentEventKind.MessageDelta, request.UserMessage + " start", MessageId: providerMessage);
            await release.Task.WaitAsync(cancellationToken);
            yield return new(AgentEventKind.MessageDelta, request.UserMessage + " end", MessageId: providerMessage);
            yield return new(AgentEventKind.MessageCompleted, MessageId: providerMessage);
        }
    }

    [Test]
    public async Task ReusedToolCallIdRejectsLateResultAfterCancellationAndAcceptsCurrentResultOnce()
    {
        var timeout = TimeSpan.FromSeconds(5);
        var first = AgentTurnId.New();
        var second = AgentTurnId.New();
        var call = AgentToolCallId.New();
        var firstRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var drained = new System.Collections.Concurrent.ConcurrentQueue<AgentTurnId>();
        var provider = new RuntimeStreamTestScriptedProvider(Script);
        var authority = new FakeAuthority();
        await using var runtime = new AgentRuntime([provider], authority);
        var session = await runtime.StartSessionAsync(new("scripted"), CancellationToken.None).WaitAsync(timeout);
        var adapter = provider.Sessions.Single();

        var firstStream = Start(first, firstRequested);
        await firstRequested.Task.WaitAsync(timeout);
        await runtime.CancelTurnAsync(session, first, CancellationToken.None).WaitAsync(timeout);
        var cancelled = await firstStream.WaitAsync(timeout);
        AssertTerminal(cancelled, first, AgentEventKind.ToolFailed, AgentToolResultStatus.Cancelled, AgentTurnOutcome.Cancelled);
        Assert.That(drained.Single(), Is.EqualTo(first));
        Assert.That(adapter.DisposedSignal.Task.IsCompleted, Is.False);

        var secondStream = Start(second, secondRequested);
        var late = new AgentToolResult(session, first, call, AgentToolResultStatus.Succeeded, "late");
        var current = new AgentToolResult(session, second, call, AgentToolResultStatus.Succeeded, "current");
        try
        {
            await secondRequested.Task.WaitAsync(timeout);
            AssertRejected(late);
            Assert.That(adapter.Results, Is.Empty);
            await runtime.SubmitToolResultAsync(current, CancellationToken.None).WaitAsync(timeout);
            AssertRejected(current);
            Assert.That(secondStream.IsCompleted, Is.False);
        }
        finally
        {
            adapter.Release.TrySetResult();
        }

        var completed = await secondStream.WaitAsync(timeout);
        AssertTerminal(completed, second, AgentEventKind.ToolCompleted, AgentToolResultStatus.Succeeded, AgentTurnOutcome.Completed);
        Assert.That(adapter.Results.Single(), Is.EqualTo(current));
        Assert.That(drained, Is.EqualTo(new[] { first, second }));
        await runtime.CloseSessionAsync(session, CancellationToken.None).WaitAsync(timeout);
        Assert.That(adapter.DisposedSignal.Task.IsCompletedSuccessfully, Is.True);

        Task<List<AgentEvent>> Start(AgentTurnId turn, TaskCompletionSource requested)
        {
            authority.Bind(session, turn, call, AgentApprovalId.New());
            return ConsumeAsync(runtime.RunTurnAsync(session, Request(turn), CancellationToken.None), item =>
            {
                if (item.Kind == AgentEventKind.ToolRequested) requested.TrySetResult();
            });
        }

        void AssertRejected(AgentToolResult result) =>
            Assert.That(Assert.ThrowsAsync<AgentRuntimeException>(async () =>
                await runtime.SubmitToolResultAsync(result, CancellationToken.None).WaitAsync(timeout))!.Code,
                Is.EqualTo("UnknownToolCall"));

        void AssertTerminal(List<AgentEvent> events, AgentTurnId turn, AgentEventKind kind,
            AgentToolResultStatus status, AgentTurnOutcome outcome)
        {
            Assert.That(events.All(e => e.SessionId == session && e.TurnId == turn), Is.True);
            Assert.That(events.Single(e => e.Kind == AgentEventKind.ToolRequested).ToolCallId, Is.EqualTo(call));
            var terminal = events.Single(e => e.Kind is AgentEventKind.ToolCompleted or AgentEventKind.ToolFailed);
            Assert.That(terminal.ToolCallId, Is.EqualTo(call));
            Assert.That(terminal.Kind, Is.EqualTo(kind));
            Assert.That(terminal.ToolStatus, Is.EqualTo(status));
            Assert.That(events.Single(e => e.Kind == AgentEventKind.TaskCompleted).Outcome, Is.EqualTo(outcome));
            Assert.That(events.Last().Kind, Is.EqualTo(AgentEventKind.TaskCompleted));
        }

        async IAsyncEnumerable<AgentProviderEvent> Script(RuntimeStreamTestScriptedSession scripted,
            AgentTurnRequest request, [EnumeratorCancellation] CancellationToken token)
        {
            try
            {
                yield return new(AgentEventKind.ToolRequested, ToolCallId: call);
                await scripted.NextResultAsync(token);
                await scripted.Release.Task.WaitAsync(token);
                yield return new(AgentEventKind.TaskCompleted);
                yield return new(AgentEventKind.TaskCompleted);
            }
            finally
            {
                drained.Enqueue(request.TurnId);
            }
        }
    }

    private static AgentTurnRequest Request(AgentTurnId turn) => new(turn, "hello", "tab", 1);

    private static async Task<List<AgentEvent>> ConsumeAsync(IAsyncEnumerable<AgentEvent> stream, Action<AgentEvent>? onEvent = null)
    {
        var events = new List<AgentEvent>();
        await foreach (var item in stream)
        {
            events.Add(item);
            onEvent?.Invoke(item);
        }

        return events;
    }
}
