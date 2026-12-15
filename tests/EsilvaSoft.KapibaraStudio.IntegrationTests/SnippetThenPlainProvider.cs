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

/// <summary>First request returns a snippet with an empty placeholder 1; every later request (from inside that
/// placeholder) returns a plain, non-snippet item — exactly the shape ARB-05 needs to accept a list item without
/// disturbing the outer snippet session.</summary>
internal sealed class SnippetThenPlainProvider : ICompletionProvider
{
    private int _calls;
    public CompletionProviderKind Kind => CompletionProviderKind.Traditional;
    public ValueTask<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
    {
        var item = Interlocked.Increment(ref _calls) == 1
            ? new CompletionItem("snippet", "condição", "Snippet de teste", CompletionItemKind.Snippet,
                new(request.Context.ReplaceSpan, request.Context.ReplaceSpan, "${1}: ${2:second}$0", true), "condição", 0, CompletionSource.Snippet)
            : new CompletionItem("chosen", "chosen", "Item aceito dentro do snippet", CompletionItemKind.Text,
                new(request.Context.ReplaceSpan, request.Context.ReplaceSpan, "chosen"), "chosen", 0, CompletionSource.Catalog);
        return ValueTask.FromResult(new CompletionResponse(request, new(request.Context.Version, [item], false)));
    }
}
