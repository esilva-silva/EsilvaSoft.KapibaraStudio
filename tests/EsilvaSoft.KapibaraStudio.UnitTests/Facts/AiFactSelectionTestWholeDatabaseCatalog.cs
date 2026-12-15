using System.Globalization;
using System.Reflection;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Facts;

/// <summary>Catálogo que devolve o banco inteiro a qualquer consulta; recortar é responsabilidade do seletor.</summary>
internal sealed class AiFactSelectionTestWholeDatabaseCatalog : IKnowledgeCatalog
{
    public CatalogResult Query(CatalogQuery query, CancellationToken cancellationToken = default)
    {
        var candidates = new List<CatalogCandidate>();
        foreach (var collection in AiFactSelectionTests.Collections)
        {
            var scope = new CatalogScope(ConnectionIdentity.From(AiFactSelectionTests.Profile), AiFactSelectionTests.Database, collection);
            if (query.Kinds.HasFlag(SymbolKinds.Collection))
                candidates.Add(new(new(collection, SymbolKind.Collection, collection, "coleção " + collection) { Scope = scope }, CatalogMatch.Prefix));
            if (!query.Kinds.HasFlag(SymbolKinds.Field)) continue;
            var schema = new SchemaBuilder().AddDocuments(["{\"_id\":1,\"" + collection + "Campo\":\"texto\"}"]).Build();
            foreach (var field in schema.Descendants())
                candidates.Add(new(new(collection + ":" + field.Path, SymbolKind.Field, field.Name, "") { Scope = scope, Field = field }, CatalogMatch.Prefix));
        }
        return new(candidates, CatalogCompleteness.Complete);
    }
}
