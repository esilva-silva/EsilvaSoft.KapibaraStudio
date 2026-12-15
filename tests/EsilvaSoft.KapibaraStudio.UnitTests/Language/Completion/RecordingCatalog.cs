using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Completion;

internal sealed class RecordingCatalog : IKnowledgeCatalog
{
    public CatalogQuery? LastQuery { get; private set; }

    public CatalogResult Query(CatalogQuery query, CancellationToken cancellationToken = default)
    {
        LastQuery = query;
        return new([new(new("field/name", SymbolKind.Field, "Name", "string"), CatalogMatch.Prefix)], CatalogCompleteness.Complete);
    }
}
