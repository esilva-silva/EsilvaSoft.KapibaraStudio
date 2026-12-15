using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;



namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class CompletionTokenizerFake : ITokenizer
{
    public IReadOnlyList<int> Encode(string text) => text switch
    {
        "<|fim_prefix|>" => [100001], "<|fim_suffix|>" => [100002], "<|fim_middle|>" => [100003],
        _ => text.Select(c => (int)c).ToArray()
    };
    public string Decode(IEnumerable<int> tokens) => new(tokens.Select(i => (char)i).ToArray());
}
