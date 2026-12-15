using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Cases;

internal sealed class DeterministicNamespaceCatalog : IKnowledgeCatalog
{
    private static readonly CatalogSymbol[] Symbols =
    [
        new("fixture/connection/relatorios", SymbolKind.Connection, "relatorios", "Perfil de teste"),
        new("fixture/database/Vendas", SymbolKind.Database, "Vendas", "Banco de teste"),
        new("fixture/collection/pedidos-2025", SymbolKind.Collection, "pedidos-2025", "Coleção de teste")
    ];

    public CatalogQuery? LastQuery { get; private set; }

    public CatalogResult Query(CatalogQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LastQuery = query;
        var candidates = Symbols
            .Where(symbol => query.Kinds.HasFlag(ToKinds(symbol.Kind)))
            .Where(symbol => symbol.Name.StartsWith(query.Prefix, StringComparison.OrdinalIgnoreCase))
            .Select(symbol => new CatalogCandidate(symbol, CatalogMatch.Prefix))
            .ToArray();
        return new CatalogResult(candidates, CatalogCompleteness.Complete);
    }

    private static SymbolKinds ToKinds(SymbolKind kind) => kind switch
    {
        SymbolKind.Connection => SymbolKinds.Connection,
        SymbolKind.Database => SymbolKinds.Database,
        SymbolKind.Collection => SymbolKinds.Collection,
        _ => SymbolKinds.None
    };
}
