using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed record AutocompleteCapture(string RawText, AutocompleteResult Completion, bool IsComplete)
{
    public int PrefixCacheReusedTokens { get; init; }
}
