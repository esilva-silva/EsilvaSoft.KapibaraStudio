using System.Diagnostics;
using NUnit.Framework;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Completion;
internal sealed class StaticCatalog(CatalogCompleteness completeness, params CatalogSymbol[] symbols) : IKnowledgeCatalog
{
    public CatalogResult Query(CatalogQuery query, CancellationToken cancellationToken = default) =>
        new(symbols.Select(symbol => new CatalogCandidate(symbol, CatalogMatch.Prefix)).ToArray(), completeness);
}
