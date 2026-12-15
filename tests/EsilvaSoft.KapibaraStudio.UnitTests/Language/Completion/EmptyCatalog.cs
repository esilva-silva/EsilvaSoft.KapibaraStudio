using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Completion;

internal sealed class EmptyCatalog : IKnowledgeCatalog
{
    public CatalogResult Query(CatalogQuery query, CancellationToken cancellationToken = default) => new([], CatalogCompleteness.Complete);
}
