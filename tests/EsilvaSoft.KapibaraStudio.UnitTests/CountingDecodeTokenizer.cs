using System.Text;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.UnitTests.TokenCounting;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Conta quantos tokens passaram por <see cref="ITokenizer.Decode"/>, somando todas as chamadas.</summary>
internal sealed class CountingDecodeTokenizer(ITokenizer inner) : ITokenizer
{
    public int DecodedTokens { get; private set; }
    public void Reset() => DecodedTokens = 0;
    public IReadOnlyList<int> Encode(string text) => inner.Encode(text);
    public string Decode(IEnumerable<int> tokens)
    {
        var materialized = tokens.ToArray();
        DecodedTokens += materialized.Length;
        return inner.Decode(materialized);
    }
}
