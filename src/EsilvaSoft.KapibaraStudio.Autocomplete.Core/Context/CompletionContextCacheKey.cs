using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;

/// <summary>A chave inclui a referência ao schema de entrada para invalidar análises anteriores ao carregamento.</summary>
internal readonly record struct CompletionContextCacheKey(TextSnapshotVersion Version, int Caret, EditorDialects Dialect,
    CatalogScope? Scope, CompletionTrigger Trigger, CollectionSchema? InputSchema)
{
    public static CompletionContextCacheKey From(ContextRequest request) =>
        new(request.Snapshot.Version, request.ValidCaret, request.Dialect, request.TabScope, request.Trigger, request.InputSchema);
}
