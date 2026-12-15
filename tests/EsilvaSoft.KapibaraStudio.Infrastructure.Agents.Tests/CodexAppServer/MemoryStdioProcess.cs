using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.CodexAppServer;

/// <summary>Controlled duplex endpoint; no process, environment or filesystem is acquired.</summary>
internal sealed class MemoryStdioProcess : IAgentStdioProcess
{
    private readonly InputStream _output = new();
    private readonly InputWriter _input = new();
    public int Id => 123;
    public Stream StandardOutput => _output;
    public TextWriter StandardInput => _input;
    public int KillCount { get; private set; }
    public int DisposeCount { get; private set; }
    public Exception? WriteFailure { get => _input.Failure; set => _input.Failure = value; }
    public TaskCompletionSource? WriteEntered { get => _input.Entered; set => _input.Entered = value; }
    public TaskCompletionSource? ReleaseWrite { get => _input.Release; set => _input.Release = value; }

    public void Send(string frame) => SendBytes(Encoding.UTF8.GetBytes(frame + "\n"));
    public void SendBytes(byte[] bytes) => _output.Chunks.Writer.TryWrite(bytes);
    public void CloseOutput() => _output.Chunks.Writer.TryComplete();
    public async Task<JsonElement> NextWrittenAsync()
    {
        var text = await _input.Frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }
    public void KillTree() { KillCount++; CloseOutput(); }
    public ValueTask DisposeAsync() { DisposeCount++; CloseOutput(); return ValueTask.CompletedTask; }
}
