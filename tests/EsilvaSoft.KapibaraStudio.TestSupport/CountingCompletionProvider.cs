using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;

namespace EsilvaSoft.KapibaraStudio.Testing;


/// <summary>Encaminha para o provedor real e conta as consultas; não altera o resultado.</summary>
internal sealed class CountingCompletionProvider(ICompletionProvider inner, Action onRequest) : ICompletionProvider
{
    public CompletionProviderKind Kind => inner.Kind;

    public ValueTask<CompletionResponse> CompleteAsync(CompletionRequest request, CancellationToken cancellationToken = default)
    {
        onRequest();
        return inner.CompleteAsync(request, cancellationToken);
    }
}
