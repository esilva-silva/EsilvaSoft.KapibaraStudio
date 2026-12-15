using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;


/// <summary>Encaminha ao provedor real, mas só devolve quando o teste liberar; ignora o token de propósito.</summary>
internal sealed class GatedCompletionProvider(ICompletionProvider inner, TaskCompletionSource entered, TaskCompletionSource release) : ICompletionProvider
{
    public CompletionProviderKind Kind => inner.Kind;

    public async ValueTask<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
    {
        var response = await inner.CompleteAsync(request, cancellationToken);
        entered.TrySetResult();
        await release.Task;
        return response;
    }
}
