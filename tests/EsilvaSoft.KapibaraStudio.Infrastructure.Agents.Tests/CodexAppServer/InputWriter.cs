using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.CodexAppServer;

internal sealed class InputWriter : TextWriter
{
    private readonly StringBuilder _buffer = new();
    public readonly Channel<string> Frames = Channel.CreateUnbounded<string>();
    public Exception? Failure;
    public TaskCompletionSource? Entered;
    public TaskCompletionSource? Release;
    public override Encoding Encoding => Encoding.UTF8;
    public override async Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Entered?.TrySetResult();
        if (Release is { } release) await release.Task.WaitAsync(cancellationToken);
        if (Failure is { } failure) throw failure;
        _buffer.Append(buffer.Span);
    }
    public override Task FlushAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Frames.Writer.TryWrite(_buffer.ToString());
        _buffer.Clear();
        return Task.CompletedTask;
    }
}
