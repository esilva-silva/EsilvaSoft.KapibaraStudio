using System.Text;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;

internal sealed class ByteLevelTokenizer : ITokenizer
{
    public IReadOnlyList<int> Encode(string text) => Encoding.UTF8.GetBytes(text).Select(value => (int)value).ToArray();
    public string Decode(IEnumerable<int> tokens) => Encoding.UTF8.GetString(tokens.Select(token => (byte)token).ToArray());
    public IIncrementalDecoder CreateIncrementalDecoder() => new ByteLevelDecoder();
}
