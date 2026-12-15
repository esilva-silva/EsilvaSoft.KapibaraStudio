using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class RefusedMetadataSource : ICatalogSource
{
    public SymbolKinds ProvidedKinds => SymbolKinds.Field | SymbolKinds.QueryOperator;
    public CatalogCompleteness Collect(CatalogQuery query, ICollection<CatalogCandidate> sink, CancellationToken cancellationToken) =>
        throw new AssertionException("Fonte de metadados não pode ser consultada pelo export.");
}
