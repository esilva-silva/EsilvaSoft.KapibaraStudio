using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceInlineCompletion
{
    private long _inlineCompletionRequestId;
    private readonly CompletionContextCache _inlineContextCache = new();
    // Identidade e contador de versão do caminho automático, separados dos da lista explícita pelo mesmo motivo do
    // cache acima. Só são usados quando a origem do texto não é um snapshot do editor (testes e chamadas por string).
    private readonly long _inlineCompletionDocumentId = TextSnapshotVersion.NewDocumentId();
    private readonly object _inlineSnapshotGate = new();
    private string _inlineSnapshotText = "";
    private long _inlineSnapshotSequence;

    internal StringTextSnapshot CreateSnapshot(string text)
    {
        TextSnapshotVersion version;
        lock (_inlineSnapshotGate)
        {
            if (!string.Equals(_inlineSnapshotText, text, StringComparison.Ordinal))
            {
                _inlineSnapshotText = text;
                _inlineSnapshotSequence++;
            }
            version = new TextSnapshotVersion(_inlineCompletionDocumentId, _inlineSnapshotSequence);
        }
        return new StringTextSnapshot(text, version);
    }

    internal async Task<InlineCompletionSuggestion?> GetAsync(
        ITextSnapshot snapshot,
        int capturedCaret,
        CatalogScope? scope,
        CollectionSchema? inputSchema,
        ICompletionProvider provider,
        CancellationToken token)
    {
        var requestId = Interlocked.Increment(ref _inlineCompletionRequestId);
        return await Task.Run(async () =>
        {
            var context = _inlineContextCache.Analyze(
                new ContextRequest(snapshot, capturedCaret, EditorDialects.Console, scope, CompletionTrigger.Automatic) { InputSchema = inputSchema }, token).Context;
            var request = new CompletionRequest(context, requestId, 0);
            var response = await provider.CompleteAsync(request, token);
            token.ThrowIfCancellationRequested();
            // Resposta de outro pedido desta aba nunca vira ghost, mesmo que o provedor ignore o cancelamento.
            if (!response.IsFor(request) || response.List.Items.Count == 0) return null;
            return InlineCompletionSuggestion.TryCreate(context, response.List.Items[0], snapshot, capturedCaret);
        }, token);
    }
}
