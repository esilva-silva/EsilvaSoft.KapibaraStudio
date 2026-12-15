namespace EsilvaSoft.KapibaraStudio.Core;

internal sealed record IndexRedundancyParsedIndex(string Name, IReadOnlyList<IndexRedundancyKeyPart> Keys, bool IsEligible, string? PartialFilter = null, string? Collation = null);
