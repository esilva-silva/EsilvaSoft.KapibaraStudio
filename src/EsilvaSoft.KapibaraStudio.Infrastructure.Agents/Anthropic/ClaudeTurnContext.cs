using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>Estado privado de um turno. Tokens separados distinguem cancelamento do usuário de prazo esgotado.</summary>
internal sealed class ClaudeTurnContext : IDisposable
{
    private readonly CancellationTokenSource _user = new();
    private readonly CancellationTokenSource _work;

    public ClaudeTurnContext(AgentTurnId turnId, TimeSpan maxDuration)
    {
        TurnId = turnId;
        _work = CancellationTokenSource.CreateLinkedTokenSource(_user.Token);
        _work.CancelAfter(maxDuration);
    }

    public AgentTurnId TurnId { get; }

    /// <summary>Cancelado pelo usuário, pelo consumidor ou pelo descarte da sessão: encerra sem novo evento.</summary>
    public CancellationToken UserToken => _user.Token;

    /// <summary>Inclui o prazo máximo do turno; esgotado sem cancelamento do usuário vira erro seguro.</summary>
    public CancellationToken WorkToken => _work.Token;

    public ConcurrentDictionary<AgentToolCallId, ClaudePendingToolCall> Pending { get; } = new();

    public void Cancel()
    {
        try
        {
            _user.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        foreach (var pending in Pending.Values)
        {
            pending.Result.TrySetCanceled();
        }
    }

    public void Dispose()
    {
        _work.Dispose();
        _user.Dispose();
    }
}
