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

internal sealed class SnippetTraditionalProvider : ICompletionProvider
{
    public CompletionProviderKind Kind => CompletionProviderKind.Traditional;
    public ValueTask<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
    {
        var item = new CompletionItem("snippet", "condição", "Snippet de teste", CompletionItemKind.Snippet,
            new(request.Context.ReplaceSpan, request.Context.ReplaceSpan, "${1:first}: ${2:second}$0", true), "condição", 0, CompletionSource.Snippet);
        return ValueTask.FromResult(new CompletionResponse(request, new(request.Context.Version, [item], false)));
    }
}
