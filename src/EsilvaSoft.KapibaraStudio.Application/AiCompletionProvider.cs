using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// O provider da IA explícita: contexto rico sob orçamento, prioridade interativa e candidato seguro.
/// </summary>
/// <remarks>
/// <para><strong>Papel.</strong> Atende somente a solicitação explícita do editor. O autocomplete normal é
/// determinístico; <see cref="AiAutocompleteProvider"/> permanece separado para avaliação no KapiLab.</para>
/// <para><strong>Prioridade.</strong> Todo pedido sai como <see cref="AiRequestPriority.Interactive"/>, seja qual for
/// a prioridade escrita no <see cref="AiGenerationRequest"/>. É o que faz <c>Ctrl+;</c> preemptar uma geração de
/// fundo em andamento, e não o contrário.</para>
/// <para><strong>Sem duplicar runtime.</strong> O provider não conhece <see cref="ILocalModelRuntime"/> e não
/// constrói serviço nenhum: ele delega ao <see cref="AiGenerationPipeline"/> recebido, que por sua vez usa o
/// <see cref="ILocalAiModelService"/> injetado. Construído a partir do mesmo serviço que o
/// <see cref="AiAutocompleteProvider"/>, os dois compartilham literalmente a mesma instância — e, com ela, a fila de
/// prioridade, o cooldown e o modelo carregado.</para>
/// </remarks>
/// <param name="pipeline">Camada de geração compartilhada.</param>
public sealed class AiCompletionProvider(AiGenerationPipeline pipeline) : IAiCompletionProvider
{
    private readonly AiGenerationPipeline _pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));

    /// <inheritdoc />
    public ILocalAiModelService Models => _pipeline.Models;

    /// <inheritdoc />
    public IAsyncEnumerable<AiCompletionUpdate> RequestAsync(AiGenerationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        // O pedido explícito pode carregar o modelo sob demanda: quem apertou o atalho aceita esperar a carga.
        return _pipeline.StreamAsync(request with { Priority = AiRequestPriority.Interactive }, cancellationToken);
    }
}
