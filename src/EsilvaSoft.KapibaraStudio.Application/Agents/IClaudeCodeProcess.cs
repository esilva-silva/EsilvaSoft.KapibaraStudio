namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Processo isolado por operação, com captura limitada de stderr e propriedade da árvore.</summary>
public interface IClaudeCodeProcess : IAsyncDisposable
{
    Stream StandardOutput { get; }
    StreamWriter StandardInput { get; }
    bool HasExited { get; }
    int? ExitCode { get; }
    bool WasKilled { get; }
    string StderrSnapshot { get; }
    void KillTree();
    Task<bool> WaitForExitAsync(TimeSpan timeout);
}
