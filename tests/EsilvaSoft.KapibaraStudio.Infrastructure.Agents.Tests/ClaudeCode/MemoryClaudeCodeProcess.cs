using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.ClaudeCode;


internal sealed class MemoryClaudeCodeProcess(string[] arguments, Stream output, int processExitCode = 0) : IClaudeCodeProcess
{
    private bool _exited;
    public Task ReadStarted => output is PendingOutputStream pending ? pending.ReadStarted.Task : Task.CompletedTask;
    public void ReleaseOutput()
    {
        if (output is PendingOutputStream pending) pending.Release();
    }
    private readonly MemoryStream _input = new();
    public string[] Arguments { get; } = arguments;
    public Stream StandardOutput => output;
    public StreamWriter StandardInput { get; } = new(new MemoryStream(), new UTF8Encoding(false));
    public bool HasExited => _exited || WasKilled;
    public int? ExitCode => HasExited ? processExitCode : null;
    public bool WasKilled { get; private set; }
    public int KillRequests { get; private set; }
    public string StderrSnapshot => string.Empty;
    public bool Disposed { get; private set; }
    public long InputBytesWritten { get; private set; }
    public void KillTree()
    {
        KillRequests++;
        WasKilled = true;
    }
    public Task<bool> WaitForExitAsync(TimeSpan timeout)
    {
        // EOF significa que o filho encerrou stdout; preservar o exit code deixa a camada de turno classificar crash vs. truncamento.
        if (output is MemoryStream memory && memory.Position >= memory.Length ||
            output is PendingOutputStream pending && pending.IsAtEnd)
            _exited = true;
        return Task.FromResult(HasExited);
    }
    public ValueTask DisposeAsync()
    {
        Disposed = true;
        InputBytesWritten = ((MemoryStream)StandardInput.BaseStream).ToArray().LongLength;
        StandardInput.Dispose();
        output.Dispose();
        _input.Dispose();
        return ValueTask.CompletedTask;
    }
}
