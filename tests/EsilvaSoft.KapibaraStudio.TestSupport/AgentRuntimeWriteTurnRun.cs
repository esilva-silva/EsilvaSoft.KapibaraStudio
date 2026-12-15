using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

/// <summary>Consumes one turn in the background, as the chat UI does.</summary>
internal sealed class AgentRuntimeWriteTurnRun
{
    private readonly ConcurrentQueue<AgentEvent> _seen = new();

    public AgentRuntimeWriteTurnRun(AgentSessionId sessionId, AgentTurnId turnId, IAsyncEnumerable<AgentEvent> stream)
    {
        SessionId = sessionId;
        TurnId = turnId;
        Completion = Task.Run(async () =>
        {
            var events = new List<AgentEvent>();
            await foreach (var item in stream)
            {
                events.Add(item);
                _seen.Enqueue(item);
            }

            return events;
        });
    }

    public AgentSessionId SessionId { get; }

    public AgentTurnId TurnId { get; }

    public Task<List<AgentEvent>> Completion { get; }

    public IReadOnlyList<AgentEvent> Seen => [.. _seen];

    public async Task<AgentEvent> WaitForAsync(Func<AgentEvent, bool> match)
    {
        var deadline = DateTime.UtcNow + AgentRuntimeWriteRig.Wait;
        while (true)
        {
            if (_seen.FirstOrDefault(match) is { } found)
            {
                return found;
            }

            if (Completion.IsCompleted || DateTime.UtcNow > deadline)
            {
                throw new InvalidOperationException("Evento esperado não publicado: " +
                    string.Join(", ", _seen.Select(item => item.Kind + ":" + item.ErrorCode)));
            }

            await Task.Delay(5);
        }
    }

    public Task<AgentEvent> ApprovalRequestedAsync() =>
        WaitForAsync(static item => item.Kind == AgentEventKind.ApprovalRequested);

    public async Task<List<AgentEvent>> EndAsync() => await Completion.WaitAsync(AgentRuntimeWriteRig.Wait);
}
