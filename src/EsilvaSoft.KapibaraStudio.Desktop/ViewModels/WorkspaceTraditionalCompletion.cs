using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceTraditionalCompletion : IDisposable
{
    private static long _traditionalDocumentId;
    private readonly long _traditionalCompletionDocumentId = Interlocked.Increment(ref _traditionalDocumentId);
    private readonly object _traditionalContextGate = new();
    private readonly CompletionContextCache _traditionalContextCache = new();
    /// <summary>Owns cancellation of the traditional list request for this tab only; never shared with another tab or view.</summary>
    private readonly EditorRequestScope _traditionalRequestScope = new();
    private readonly object _traditionalRequestGate = new();
    private string _traditionalSnapshotText = "";
    private long _traditionalSnapshotSequence;
    private long _traditionalCompletionRequestId;
    private long _traditionalOwnedRequestId;

    internal void Cancel() => _traditionalRequestScope.Cancel();
    public void Dispose() => _traditionalRequestScope.Dispose();

    internal StringTextSnapshot CreateSnapshot(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        TextSnapshotVersion version;
        lock (_traditionalContextGate)
        {
            if (!string.Equals(_traditionalSnapshotText, text, StringComparison.Ordinal))
            {
                _traditionalSnapshotText = text;
                _traditionalSnapshotSequence++;
            }
            version = new TextSnapshotVersion(_traditionalCompletionDocumentId, _traditionalSnapshotSequence);
        }

        return new StringTextSnapshot(text, version);
    }

    internal async Task<TraditionalCompletionResult> GetAsync(
        ITextSnapshot snapshot,
        int caret,
        CompletionTrigger trigger,
        ICompletionProvider provider,
        CatalogScope? scope,
        Func<CatalogScope, CollectionSchema?> readInputSchema,
        CancellationToken token)
    {
        var dialect = EditorDialects.Console;
        var capturedCaret = Math.Clamp(caret, 0, snapshot.Length);
        var requestId = Interlocked.Increment(ref _traditionalCompletionRequestId);
        EditorRequestScope.RequestLease lease;
        lock (_traditionalRequestGate)
        {
            // Request ids are issued before this gate. If an older caller was descheduled before acquiring it, a newer
            // caller may already own the tab; the older request must then stop without replacing or cancelling it.
            if (requestId <= _traditionalOwnedRequestId)
                throw new OperationCanceledException("Uma solicitação de sugestões mais recente desta aba já obteve a posse.");

            _traditionalOwnedRequestId = requestId;
            var ownershipContext = new CompletionContext(
                snapshot.Version, dialect, SymbolKinds.None, string.Empty, new TextSpan(capturedCaret, 0));
            lease = _traditionalRequestScope.Begin(new CompletionRequest(ownershipContext, requestId, 0));
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, lease.CancellationToken);
        // Captured before the await: PipelineInputSchema reads the metadata cache with Peek, never scheduling I/O.
        var inputSchema = scope is null ? null : readInputSchema(scope);
        var response = await Task.Run(async () =>
        {
            var context = _traditionalContextCache.Analyze(
                new ContextRequest(snapshot, capturedCaret, dialect, scope, trigger) { InputSchema = inputSchema }, linked.Token).Context;
            var request = new CompletionRequest(context, requestId, 0);
            var result = await provider.CompleteAsync(request, linked.Token);
            // A concurrent, newer invocation of this same tab superseded this one; discard even if the provider
            // ignored cancellation and still returned a response (CompletionResponse.IsFor as the explicit guard).
            if (!lease.IsCurrent || !result.IsFor(request))
                throw new OperationCanceledException("Uma solicitação de sugestões mais recente desta aba substituiu esta resposta.");
            return result;
        }, linked.Token);
        return new(response.List.Items, response.List.IsIncomplete, response.Request.Context);
    }
}
