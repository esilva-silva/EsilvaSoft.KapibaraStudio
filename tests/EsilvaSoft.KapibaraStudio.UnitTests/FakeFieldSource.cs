using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;


/// <summary>Fixed-size stand-in for a kind-producing source (metadata today, learned schema in L15), used to exercise
/// <see cref="KnowledgeCatalog"/>'s shared-kind quota without depending on the real catalog sources' internal shape.</summary>
internal sealed class FakeFieldSource(string tag, int count) : ICatalogSource
{
    public SymbolKinds ProvidedKinds => SymbolKinds.Field;

    public CatalogCompleteness Collect(CatalogQuery query, ICollection<CatalogCandidate> sink, CancellationToken cancellationToken)
    {
        var remaining = query.MaximumCandidates - sink.Count;
        var toAdd = Math.Max(0, Math.Min(remaining, count));
        for (var index = 0; index < toAdd; index++)
            sink.Add(new(new CatalogSymbol($"{tag}:{index}", SymbolKind.Field, $"{tag}{index}", tag), CatalogMatch.Any));
        return toAdd >= count ? CatalogCompleteness.Complete : CatalogCompleteness.Partial;
    }
}
