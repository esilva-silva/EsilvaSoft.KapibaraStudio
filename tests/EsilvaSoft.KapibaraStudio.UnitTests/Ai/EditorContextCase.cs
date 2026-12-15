using System.Globalization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Ai;

/// <summary>
/// One case of the frozen editor-context-v1 corpus. <paramref name="Resolve"/> either replays a captured tab
/// through <see cref="AutocompleteContextBuilder.Build(AutocompleteContextSnapshot, AutocompleteSettings)"/> or hand-builds an <see cref="AutocompleteRequest"/>
/// directly, to reach branches that <c>Build</c> itself can never produce (an unterminated header, a blank
/// context). <paramref name="Tags"/> feed <c>EditorContextV1GoldenTests.CorpusCoversEveryBranch</c>; every entry in
/// <c>EditorContextV1GoldenTests.RequiredTags</c> must be claimed by at least one case.
/// </summary>
public sealed record EditorContextCase(string Id, IReadOnlyList<string> Tags, Func<AutocompleteRequest> Resolve)
{
    public override string ToString() => Id;
}
