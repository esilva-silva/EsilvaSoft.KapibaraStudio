using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed record DatabaseDefinitionPreviewManifest(int FormatVersion,
    IReadOnlyList<PreviewCollection>? Collections, IReadOnlyList<PreviewView>? Views)
{
    public DatabaseDefinitionManifest? Definitions { get; init; }
}
