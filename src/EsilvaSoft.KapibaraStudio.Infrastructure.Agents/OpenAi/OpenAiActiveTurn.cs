using System.Collections.Concurrent;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

internal sealed class OpenAiActiveTurn : IDisposable
{
    private const int EventCapacity = 32;
    private readonly CancellationTokenSource _cts;

    public OpenAiActiveTurn(AgentTurnId turnId, CancellationToken external)
    {
        TurnId = turnId;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(external);
        Token = _cts.Token;
    }

    public AgentTurnId TurnId { get; }

    public CancellationToken Token { get; }

    public Channel<AgentProviderEvent> Events { get; } = Channel.CreateBounded<AgentProviderEvent>(
        new BoundedChannelOptions(EventCapacity)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.Wait,
        });

    public ConcurrentDictionary<AgentToolCallId, OpenAiPendingCall> Pending { get; } = new();

    public Task Producer { get; set; } = Task.CompletedTask;

    internal ValueTask EmitAsync(AgentProviderEvent item) => Events.Writer.WriteAsync(item, Token);

    public void Cancel()
    {
        try
        {
            _cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void AbandonPending()
    {
        foreach (var key in Pending.Keys)
        {
            if (Pending.TryRemove(key, out var pending))
            {
                pending.Completion.TrySetCanceled();
            }
        }
    }

    public void Dispose() => _cts.Dispose();
}
