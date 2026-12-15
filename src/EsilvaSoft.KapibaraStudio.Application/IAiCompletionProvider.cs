using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Autocomplete por IA pedido explicitamente pelo usuário (<c>Ctrl+;</c>).
/// </summary>
/// <remarks>
/// Contrato de fluxo, e não de resultado único: a interface devolve <see cref="IAsyncEnumerable{T}"/> porque a
/// prévia inline progressiva da Fase 4.3 consome as atualizações conforme chegam. Quem só quer o desfecho usa
/// <see cref="AiCompletionProviderExtensions.GetCandidateAsync"/>.
/// </remarks>
public interface IAiCompletionProvider
{
    /// <summary>Serviço de modelo compartilhado por todas as modalidades de IA.</summary>
    ILocalAiModelService Models { get; }

    /// <summary>Executa o pedido explícito e transmite prévias, candidato final ou recusa tipada.</summary>
    /// <param name="request">Pedido já capturado, com fatos e janela do editor.</param>
    /// <param name="cancellationToken">Cancelamento cooperativo (<c>Esc</c>, nova edição, troca de aba).</param>
    IAsyncEnumerable<AiCompletionUpdate> RequestAsync(AiGenerationRequest request, CancellationToken cancellationToken = default);
}
