using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SequencedTraditionalProvider : ICompletionProvider
{
    private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _calls;
    public CompletionProviderKind Kind => CompletionProviderKind.Traditional;
    public Task Entered => _entered.Task;
    public void Release() => _release.TrySetResult();

    public async ValueTask<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
    {
        var call = Interlocked.Increment(ref _calls);
        if (call == 1) { _entered.TrySetResult(); await _release.Task; }
        var item = new CompletionItem($"item{call}", $"item{call}", "teste", CompletionItemKind.Text,
            new(request.Context.ReplaceSpan, request.Context.ReplaceSpan, $"item{call}"), $"item{call}", 0, CompletionSource.Catalog);
        return new CompletionResponse(request, new(request.Context.Version, [item], false));
    }
}
