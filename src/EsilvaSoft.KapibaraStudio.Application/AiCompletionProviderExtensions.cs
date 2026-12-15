namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Conveniências sobre o fluxo de atualizações.</summary>
public static class AiCompletionProviderExtensions
{
    /// <summary>
    /// Consome o fluxo até o fim e devolve só o candidato final, ou <see langword="null"/> em qualquer recusa. As
    /// prévias são descartadas — é a forma certa para quem não desenha prévia progressiva.
    /// </summary>
    /// <param name="provider">Provider explícito.</param>
    /// <param name="request">Pedido já capturado.</param>
    /// <param name="cancellationToken">Cancelamento cooperativo.</param>
    public static async Task<AiCompletionCandidate?> GetCandidateAsync(this IAiCompletionProvider provider,
        AiGenerationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        await foreach (var update in provider.RequestAsync(request, cancellationToken).ConfigureAwait(false))
            if (update.IsFinal) return update.Candidate;
        return null;
    }
}
