using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Completion;

internal sealed class BarrierProvider(TextSnapshotVersion newerVersion) : ICompletionProvider
{
    private readonly TaskCompletionSource _newerEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _releaseNewer = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _olderProviderCalls;

    public CompletionProviderKind Kind => CompletionProviderKind.Traditional;
    public Task NewerEntered => _newerEntered.Task;
    public int OlderProviderCalls => Volatile.Read(ref _olderProviderCalls);
    public CancellationToken NewerCancellationToken { get; private set; }
    public void ReleaseNewer() => _releaseNewer.TrySetResult();

    public async ValueTask<CompletionResponse> CompleteAsync(
        CompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Context.Version == newerVersion)
        {
            NewerCancellationToken = cancellationToken;
            _newerEntered.TrySetResult();
            await _releaseNewer.Task.WaitAsync(cancellationToken);
            return Response(request, "newer");
        }

        Interlocked.Increment(ref _olderProviderCalls);
        return Response(request, "older");
    }

    private static CompletionResponse Response(CompletionRequest request, string label)
    {
        var item = new CompletionItem(label, label, "teste", CompletionItemKind.Text,
            new(request.Context.ReplaceSpan, request.Context.ReplaceSpan, label), label, 0, CompletionSource.Catalog);
        return new CompletionResponse(request, new(request.Context.Version, [item], false));
    }
}
