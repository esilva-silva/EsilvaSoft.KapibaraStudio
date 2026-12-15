namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

internal readonly record struct CompletionRankCandidate(CompletionItem Item, CatalogMatch Match, double Score, long Ordinal);
