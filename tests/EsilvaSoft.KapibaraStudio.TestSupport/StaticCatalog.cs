using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

namespace EsilvaSoft.KapibaraStudio.Testing;


/// <summary>Catálogo estático em memória: nenhuma rede, nenhum arquivo, nenhum modelo.</summary>
internal sealed class StaticCatalog(CatalogCompleteness completeness, params CatalogSymbol[] symbols) : IKnowledgeCatalog
{
    public int Queries { get; private set; }
    public MetadataAccess? LastAccess { get; private set; }

    public CatalogResult Query(CatalogQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        Queries++;
        LastAccess = query.Access;
        return new(symbols.Select(symbol => new CatalogCandidate(symbol, CatalogMatch.Prefix)).ToArray(), completeness);
    }
}
