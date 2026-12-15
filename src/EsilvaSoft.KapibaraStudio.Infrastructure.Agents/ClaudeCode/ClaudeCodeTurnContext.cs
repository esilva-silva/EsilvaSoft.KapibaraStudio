using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Estado privado do turno: tokens separados distinguem cancelamento de prazo; o processo é encerrado no Cancel.</summary>
internal sealed class ClaudeCodeTurnContext : IDisposable
{
    private readonly CancellationTokenSource _user = new();
    private readonly CancellationTokenSource _work;
    private readonly Lock _processGate = new();
    private IClaudeCodeProcess? _process;

    public ClaudeCodeTurnContext(AgentTurnId turnId, TimeSpan maxDuration)
    {
        TurnId = turnId;
        _work = CancellationTokenSource.CreateLinkedTokenSource(_user.Token);
        _work.CancelAfter(maxDuration);
    }

    public AgentTurnId TurnId { get; }

    public string CliSessionId { get; set; } = string.Empty;

    public bool Resume { get; set; }

    /// <summary>Primeiro turno retomando um ID persistido: elegível ao fallback para uma sessão nova.</summary>
    public bool PersistedResume { get; set; }

    public bool ResumeFallback { get; set; }

    /// <summary>
    /// Verdadeiro a partir do instante em que o prompt começa a ser escrito no stdin: antes disso, cancelar não
    /// enviou nada (Cancelled); depois, o efeito na CLI é desconhecido (OutcomeUnknown).
    /// </summary>
    public bool PromptSent { get; set; }

    public CancellationToken UserToken => _user.Token;

    public CancellationToken WorkToken => _work.Token;

    /// <summary>Associa o processo; se o turno já foi cancelado, a árvore é encerrada imediatamente.</summary>
    public void Attach(IClaudeCodeProcess process)
    {
        lock (_processGate)
        {
            _process = process;
        }

        if (_work.IsCancellationRequested)
        {
            process.KillTree();
        }
    }

    public void KillProcessTree()
    {
        IClaudeCodeProcess? process;
        lock (_processGate)
        {
            process = _process;
        }

        process?.KillTree();
    }

    public void Cancel()
    {
        try
        {
            _user.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        KillProcessTree();
    }

    public void Dispose()
    {
        _work.Dispose();
        _user.Dispose();
    }
}
