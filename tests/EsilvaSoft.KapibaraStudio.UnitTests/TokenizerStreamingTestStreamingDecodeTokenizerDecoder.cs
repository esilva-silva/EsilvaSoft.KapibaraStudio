using System.Text;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.UnitTests.TokenCounting;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class TokenizerStreamingTestStreamingDecodeTokenizerDecoder(ITokenizer tokenizer) : IIncrementalDecoder
{
    private readonly Utf8IncrementalBuffer _buffer = new();
    private readonly int[] _single = new int[1];
    public string Append(int token)
    {
        _single[0] = token;
        return _buffer.Append(Encoding.UTF8.GetBytes(tokenizer.Decode(_single)));
    }
    public string Flush() => _buffer.Flush();
    public void Dispose() { }
}
