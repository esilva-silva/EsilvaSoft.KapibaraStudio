using System.Text;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.ClaudeCode;

/// <summary>Guarda no máximo N bytes do início de um fluxo e descarta o restante sem bloquear o produtor.</summary>
internal sealed class ClaudeCodeBoundedCapture(int maxBytes, UTF8Encoding utf8)
{
    private readonly Lock _gate = new();
    private readonly byte[] _buffer = new byte[maxBytes];
    private int _length;

    public async Task PumpAsync(Stream stream)
    {
        var chunk = new byte[4096];
        try
        {
            int read;
            while ((read = await stream.ReadAsync(chunk).ConfigureAwait(false)) > 0)
            {
                lock (_gate)
                {
                    var copy = Math.Min(maxBytes - _length, read);
                    if (copy > 0)
                    {
                        Array.Copy(chunk, 0, _buffer, _length, copy);
                        _length += copy;
                    }
                }
            }
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    public string Snapshot()
    {
        lock (_gate)
        {
            return utf8.GetString(_buffer, 0, _length);
        }
    }
}
