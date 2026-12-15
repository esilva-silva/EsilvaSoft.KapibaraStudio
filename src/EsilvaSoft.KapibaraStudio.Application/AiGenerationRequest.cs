using System.Runtime.CompilerServices;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Pedido de geração à IA local, já com a aba capturada e os fatos escolhidos.
/// </summary>
/// <param name="Snapshot">Aba capturada antes de qualquer await, como manda a arquitetura.</param>
/// <param name="Settings">Preferências efetivas do autocomplete.</param>
public sealed record AiGenerationRequest(AutocompleteContextSnapshot Snapshot, AutocompleteSettings Settings)
{
    /// <summary>Papel pedido ao modelo.</summary>
    public LocalModelRole Role { get; init; } = LocalModelRole.Autocomplete;

    /// <summary>Prioridade na fila do serviço de modelo.</summary>
    public AiRequestPriority Priority { get; init; } = AiRequestPriority.Interactive;

    /// <summary>Se este pedido pode carregar ou trocar o modelo.</summary>
    public AiModelLoadPolicy Load { get; init; } = AiModelLoadPolicy.LoadIfNeeded;

    /// <summary>Fatos em ordem decrescente de relevância; o corte por orçamento começa pelo fim.</summary>
    public AiFactSet Facts { get; init; } = AiFactSet.Empty;

    /// <summary>Janela sintática do cursor, quando o chamador já a construiu.</summary>
    public EditorWindow? Window { get; init; }

    /// <summary>Descartar candidato de uma geração que não terminou por conta própria.</summary>
    public bool RequireComplete { get; init; }

    /// <summary>Reserva de geração; o padrão é <see cref="AutocompleteSettings.MaximumCompletionTokens"/>.</summary>
    public int? ReservedCompletionTokens { get; init; }

    /// <summary>
    /// Limite rígido de espera deste pedido, ponta a ponta; o padrão é
    /// <see cref="AutocompleteSettings.AiTimeoutMilliseconds"/>. Nunca é uma falha por si: vencido o prazo, o que já
    /// foi gerado e é válido vira candidato parcial.
    /// </summary>
    public TimeSpan? Timeout { get; init; }

    /// <summary>Texto que o filtro de privacidade examina antes de qualquer contato com o modelo.</summary>
    internal string PrivacyProbe => Snapshot.Text + "\n" + Snapshot.Input;
}
