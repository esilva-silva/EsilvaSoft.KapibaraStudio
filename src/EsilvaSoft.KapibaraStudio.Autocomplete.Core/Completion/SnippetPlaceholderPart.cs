namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

internal sealed record SnippetPlaceholderPart(int Index, IReadOnlyList<SnippetTemplatePart> Default) : SnippetTemplatePart;
