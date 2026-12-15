using System.Text;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.UnitTests.TokenCounting;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Tokenizer cujo decodificador incremental decodifica um token por vez. É o mínimo necessário para a contagem
/// deste teste (ids ASCII); os tokenizers do produto decodificam peças em bytes, sem passar por <c>Decode</c>.
/// </summary>
internal sealed class TokenizerStreamingTestStreamingDecodeTokenizer(ITokenizer inner) : ITokenizer
{
    public IReadOnlyList<int> Encode(string text) => inner.Encode(text);
    public string Decode(IEnumerable<int> tokens) => inner.Decode(tokens);
    public IIncrementalDecoder CreateIncrementalDecoder() => new TokenizerStreamingTestStreamingDecodeTokenizerDecoder(inner);
}
