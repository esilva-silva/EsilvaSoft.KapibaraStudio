using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

/// <summary>
/// Logical, in-memory OpenAI session. One turn at a time; each turn has its own CTS, bounded event channel and
/// pending tool calls, so cancelling it never touches another session. History keeps only the user text and the final
/// assistant text of completed turns (never context, tool arguments or tool data) and is dropped on disposal.
/// </summary>
internal sealed class OpenAiAgentSession : IAgentSession
{
    private readonly OpenAiAgentProvider _provider;
    private readonly OpenAiAgentProviderOptions _options;
    private readonly OpenAiTurnRunner _runner;
    private readonly object _gate = new();
    private readonly List<(string User, string Assistant)> _history = [];
    private readonly HashSet<AgentTurnId> _turnIds = [];
    private OpenAiActiveTurn? _active;
    private bool _disposed;

    public OpenAiAgentSession(OpenAiAgentProvider provider, OpenAiAgentProviderOptions options, string model)
    {
        _provider = provider;
        _options = options;
        _runner = new OpenAiTurnRunner(provider, options, model, Commit);
    }

    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(
        AgentTurnRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        OpenAiActiveTurn turn;
        (string User, string Assistant)[] history;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_active is not null)
            {
                throw new InvalidOperationException("A sessão OpenAI já tem um turno ativo.");
            }

            if (!_turnIds.Add(request.TurnId))
            {
                throw new InvalidOperationException("Turno duplicado nesta sessão.");
            }

            turn = new OpenAiActiveTurn(request.TurnId, cancellationToken);
            _active = turn;
            history = [.. _history];
        }

        // Snapshot of the request, history and announced tools before any await.
        var tools = OpenAiToolCatalog.Create(_provider.Tools);
        var snapshot = new OpenAiTurnInput(request.UserMessage, request.AuthorizedContext, history, tools);
        turn.Producer = Task.Run(() => ProduceAsync(turn, snapshot), CancellationToken.None);
        try
        {
            await foreach (var item in turn.Events.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return item;
            }
        }
        finally
        {
            turn.Cancel();
            try
            {
                await turn.Producer.WaitAsync(_options.StopTimeout, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The producer observes the turn token; a late stop is abandoned without publishing anything.
            }

            lock (_gate)
            {
                if (ReferenceEquals(_active, turn))
                {
                    _active = null;
                }
            }

            turn.Dispose();
        }
    }

    public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);
        OpenAiActiveTurn? turn;
        lock (_gate)
        {
            turn = _active;
        }

        // Only a call this session announced in the active turn can be answered, and only once.
        if (turn is null || turn.TurnId != result.TurnId || !Enum.IsDefined(result.Status) ||
            !turn.Pending.TryRemove(result.ToolCallId, out var pending))
        {
            return Task.FromException(new InvalidOperationException("A chamada de tool não está pendente nesta sessão."));
        }

        pending.Completion.TrySetResult(result);
        return Task.CompletedTask;
    }

    // The OpenAI API adapter never asks for approvals: domain approvals belong to the runtime and the registry.
    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) =>
        Task.FromException(new NotSupportedException("O provider OpenAI não solicita aprovações."));

    public async Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken)
    {
        OpenAiActiveTurn? turn;
        lock (_gate)
        {
            turn = _active is { } active && active.TurnId == turnId ? active : null;
        }

        if (turn is null)
        {
            return;
        }

        turn.Cancel();
        // Confirms that no further request or event is produced; a hung producer surfaces as TimeoutException.
        await turn.Producer.WaitAsync(_options.StopTimeout, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        OpenAiActiveTurn? turn;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            turn = _active;
            _history.Clear();
        }

        if (turn is null)
        {
            return;
        }

        turn.Cancel();
        try
        {
            await turn.Producer.WaitAsync(_options.StopTimeout, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Disposal is best effort; the turn token is already cancelled.
        }
    }

    private async Task ProduceAsync(OpenAiActiveTurn turn, OpenAiTurnInput input)
    {
        var token = turn.Token;
        try
        {
            var failure = await _runner.RunConversationAsync(turn, input, token).ConfigureAwait(false);
            if (failure is not null)
            {
                await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.AgentError, failure)).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Cancelled turn: nothing else is requested or published. No rollback is implied.
        }
        catch (Exception)
        {
            try
            {
                await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.AgentError, OpenAiFailureCodes.ProviderFailure))
                    .ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The consumer is gone.
            }
        }
        finally
        {
            turn.AbandonPending();
            turn.Events.Writer.TryComplete();
        }
    }

    /// <summary>
    /// Grava a troca concluída no histórico em memória da sessão. Nunca descarta trocas antigas para caber no limite:
    /// <c>RunConversationAsync</c> recusa um novo turno com <c>ContextBudgetExceeded</c> assim que o histórico atinge
    /// <see cref="OpenAiAgentProviderOptions.MaxHistoryTurns"/>, então este método só é chamado enquanto ainda há espaço.
    /// </summary>
    private void Commit(OpenAiActiveTurn turn, string user, string assistant)
    {
        lock (_gate)
        {
            if (_disposed || !ReferenceEquals(_active, turn) || turn.Token.IsCancellationRequested || _options.MaxHistoryTurns == 0)
            {
                return;
            }

            _history.Add((user, assistant));
        }
    }
}
