using System.Text;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.TokenCounting;


/// <summary>Envelope que conta chamadas reais a <see cref="ITokenizer.Encode(string)"/>.</summary>
internal sealed class CountingTokenizer(ITokenizer inner) : ITokenizer
{
    public int EncodeCalls { get; private set; }
    public List<string> EncodedTexts { get; } = [];
    public IReadOnlyList<int> Encode(string text) { EncodeCalls++; EncodedTexts.Add(text); return inner.Encode(text); }
    public string Decode(IEnumerable<int> tokens) => inner.Decode(tokens);
}
