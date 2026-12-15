using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class DerivedFieldProvider : ICompletionProvider
{
    public CompletionProviderKind Kind => CompletionProviderKind.Traditional;

    public ValueTask<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
    {
        var item = new CompletionItem("pipeline.total", "$total", "Campo conhecido no contexto do pipeline", CompletionItemKind.Field,
            new(request.Context.ReplaceSpan, request.Context.ReplaceSpan, "$total"), "$total", 0, CompletionSource.Local);
        return ValueTask.FromResult(new CompletionResponse(request, new(request.Context.Version, [item], false)));
    }
}
