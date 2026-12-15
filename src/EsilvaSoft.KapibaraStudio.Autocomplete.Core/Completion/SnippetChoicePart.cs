namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

internal sealed record SnippetChoicePart(int Index, IReadOnlyList<string> Values) : SnippetTemplatePart;
