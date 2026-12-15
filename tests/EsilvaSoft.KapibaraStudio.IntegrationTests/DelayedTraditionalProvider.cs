using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class DelayedTraditionalProvider : ICompletionProvider
{
    private readonly TaskCompletionSource<CompletionRequest> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public CompletionProviderKind Kind => CompletionProviderKind.Traditional;
    public Task<CompletionRequest> Entered => _entered.Task;
    public CancellationToken RequestToken { get; private set; }
    public void Complete() => _release.TrySetResult();

    public async ValueTask<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
    {
        RequestToken = cancellationToken;
        _entered.TrySetResult(request);
        await _release.Task;
        var item = new CompletionItem("test", "changed", "teste", CompletionItemKind.Text,
            new(request.Context.ReplaceSpan, request.Context.ReplaceSpan, "changed"), "changed", 0, CompletionSource.Catalog);
        return new CompletionResponse(request, new(request.Context.Version, [item], false));
    }
}
