using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

internal sealed class ByteLevelDecoder : IIncrementalDecoder
{
    private readonly Utf8IncrementalBuffer _buffer = new();
    public string Append(int token) => _buffer.Append([(byte)token]);
    public string Flush() => _buffer.Flush();
    public void Dispose() { }
}
