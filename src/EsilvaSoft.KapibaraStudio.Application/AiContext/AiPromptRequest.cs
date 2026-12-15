using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>
/// Entrada do pipeline: a aba capturada, os fatos já selecionados e o envelope de orçamento.
/// </summary>
/// <remarks>
/// <para>A janela do editor tem duas fontes possíveis, nesta ordem. Com <see cref="Window"/> preenchida, o par de
/// textos que o pipeline corta vem da janela sintática de <see cref="EditorWindow"/> — statements inteiros, fronteira
/// da árvore tolerante — em vez do recorte por contagem de caracteres que o contrato devolve. Sem ela, o par continua
/// sendo <c>Prefix</c>/<c>Suffix</c> de <see cref="IAiContextContract.Build"/>, exatamente como antes.</para>
/// <para>Em ambos os casos o contrato recebe o mesmo <see cref="AutocompleteContextSnapshot"/> de sempre e o
/// cabeçalho que ele serializa é usado byte a byte: a janela troca o texto cortado, nunca a saída do contrato.</para>
/// </remarks>
public sealed record AiPromptRequest
{
    /// <summary>Cria o pedido a partir da aba capturada e do orçamento do modelo.</summary>
    /// <param name="snapshot">Aba capturada antes de qualquer await.</param>
    /// <param name="settings">Preferências de contexto do usuário, aplicadas pelo contrato.</param>
    /// <param name="contextTokens">Janela total do modelo, em tokens.</param>
    /// <param name="formatCost">Custo fixo do formato de prompt e reserva de geração.</param>
    public AiPromptRequest(AutocompleteContextSnapshot snapshot, AutocompleteSettings settings, int contextTokens, AiPromptFormatCost formatCost)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfNegative(formatCost.MarkerTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(formatCost.BosEosTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(formatCost.ReservedCompletionTokens);
        Snapshot = snapshot;
        Settings = settings;
        FormatCost = formatCost;
        Budget = new AiBudget(contextTokens, formatCost.ReservedCompletionTokens, formatCost.OverheadTokens);
    }

    /// <summary>Aba capturada.</summary>
    public AutocompleteContextSnapshot Snapshot { get; }

    /// <summary>Preferências do usuário.</summary>
    public AutocompleteSettings Settings { get; }

    /// <summary>Custo fixo do formato.</summary>
    public AiPromptFormatCost FormatCost { get; }

    /// <summary>Envelope derivado: <c>AvailableTokens</c> é o que sobra para cabeçalho, fatos e janela.</summary>
    public AiBudget Budget { get; }

    /// <summary>
    /// Fatos já ordenados por relevância decrescente pelo seletor; o corte por orçamento começa pelo fim da lista.
    /// </summary>
    public AiFactSet Facts { get; init; } = AiFactSet.Empty;

    /// <summary>
    /// Janela sintática do cursor, quando o chamador já a construiu com <c>EditorWindowBuilder</c>.
    /// </summary>
    /// <remarks>
    /// Opcional de propósito: ausente (ou vazia), o pipeline se comporta exatamente como antes de a janela existir.
    /// Ela também é ignorada quando <see cref="AutocompleteSettings.UseEditorContext"/> é falso — o opt-out do usuário
    /// vale para qualquer fonte de texto do editor, e não só para a do contrato.
    /// </remarks>
    public EditorWindow? Window { get; init; }
}
