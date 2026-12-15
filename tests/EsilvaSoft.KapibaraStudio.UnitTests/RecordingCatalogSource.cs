using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecordingCatalogSource : ICatalogSource
{
    public SymbolKinds ProvidedKinds => SymbolKinds.Collection | SymbolKinds.DatabaseMethod;
    public CatalogCompleteness Completeness { get; init; } = CatalogCompleteness.Complete;
    public CatalogQuery? LastQuery { get; private set; }
    public CatalogCompleteness Collect(CatalogQuery query, ICollection<CatalogCandidate> sink, CancellationToken cancellationToken)
    {
        LastQuery = query;
        return Completeness;
    }
}
