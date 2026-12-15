using System.Runtime.InteropServices;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

internal sealed class DeepSeekByteLevelDecoder(DeepSeekModelTokenizer tokenizer) : IIncrementalDecoder
{
    private readonly Utf8IncrementalBuffer _buffer = new();
    private readonly List<byte> _bytes = [];

    public string Append(int token)
    {
        _bytes.Clear();
        tokenizer.AppendBytes(token, _bytes);
        return _buffer.Append(CollectionsMarshal.AsSpan(_bytes));
    }

    public string Flush() => _buffer.Flush();
    public void Dispose() => _bytes.Clear();
}
