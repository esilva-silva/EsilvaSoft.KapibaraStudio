using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal static class RuntimeStreamTestSupport
{
    internal static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    internal const string ToolName = "list_connections";

    internal static AgentTurnRequest Request(AgentTurnId id, string message = "short") => new(id, message, "tab-1", 1);

    internal static async Task<List<AgentEvent>> CollectAsync(IAsyncEnumerable<AgentEvent> stream, Func<AgentEvent, Task>? onEvent = null)
    {
        var events = new List<AgentEvent>();
        await foreach (var item in stream)
        {
            events.Add(item);
            if (onEvent is not null)
            {
                await onEvent(item);
            }
        }

        return events;
    }

    /// <summary>Contract invariants that every normalized stream must satisfy, whatever the provider did.</summary>
    internal static void AssertStreamInvariants(List<AgentEvent> events)
    {
        Assert.That(events, Is.Not.Empty);
        Assert.That(events[0].Kind, Is.EqualTo(AgentEventKind.TaskStarted));
        Assert.That(events[^1].Kind, Is.EqualTo(AgentEventKind.TaskCompleted));
        Assert.That(events.Count(item => item.Kind == AgentEventKind.TaskCompleted), Is.EqualTo(1));
        Assert.That(events.Zip(events.Skip(1)).All(pair => pair.Second.Sequence > pair.First.Sequence), Is.True,
            "Sequence is strictly increasing.");
        Assert.That(events.Select(item => item.EventId).Distinct().Count(), Is.EqualTo(events.Count));
        Assert.That(events.Select(item => (item.SessionId, item.TurnId, item.CorrelationId)).Distinct().Count(), Is.EqualTo(1));
        Assert.That(events.All(item => item.ProtocolVersion == 1), Is.True);

        foreach (var message in events.Where(item => item.Kind == AgentEventKind.MessageStarted).Select(item => item.MessageId))
        {
            var ofMessage = events.Where(item => item.MessageId == message).ToList();
            Assert.That(ofMessage.Count(item => item.Kind == AgentEventKind.MessageStarted), Is.EqualTo(1));
            Assert.That(ofMessage.Count(item => item.Kind == AgentEventKind.MessageCompleted), Is.EqualTo(1));
            Assert.That(ofMessage[^1].Kind, Is.EqualTo(AgentEventKind.MessageCompleted), "No delta after the terminal.");
        }

        foreach (var call in events.Where(item => item.Kind == AgentEventKind.ToolRequested).Select(item => item.ToolCallId))
        {
            var ofCall = events.Where(item => item.ToolCallId == call).ToList();
            Assert.That(ofCall.Count(item => item.Kind == AgentEventKind.ToolRequested), Is.EqualTo(1));
            Assert.That(ofCall.Count(item => item.Kind is AgentEventKind.ToolCompleted or AgentEventKind.ToolFailed), Is.EqualTo(1));
            Assert.That(ofCall[^1].Kind, Is.AnyOf(AgentEventKind.ToolCompleted, AgentEventKind.ToolFailed));
        }

        foreach (var approval in events.Where(item => item.Kind == AgentEventKind.ApprovalRequested).Select(item => item.ApprovalId))
        {
            var ofApproval = events.Where(item => item.ApprovalId == approval).ToList();
            Assert.That(ofApproval.Count(item => item.Kind is AgentEventKind.ApprovalGranted or AgentEventKind.ApprovalDenied),
                Is.EqualTo(1));
        }
    }

    internal static async IAsyncEnumerable<AgentProviderEvent> RequestTool(RuntimeStreamTestScriptedSession session, [EnumeratorCancellation] CancellationToken token)
    {
        yield return new(AgentEventKind.ToolRequested, ToolCallId: AgentToolCallId.New(), ToolName: ToolName, ArgumentsJson: "{}");
        await session.NextResultAsync(token);
    }

    internal static async IAsyncEnumerable<AgentProviderEvent> AskApproval(
        RuntimeStreamTestScriptedSession session, AgentApprovalId approval, [EnumeratorCancellation] CancellationToken token)
    {
        yield return new(AgentEventKind.ApprovalRequested, ApprovalId: approval);
        await session.NextDecisionAsync(token);
    }
}
