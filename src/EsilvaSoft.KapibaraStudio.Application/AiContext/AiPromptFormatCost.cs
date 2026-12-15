using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>
/// Custo fixo que o formato de prompt do modelo cobra antes de qualquer caractere de contexto.
/// </summary>
/// <remarks>
/// Os três campos existem separados porque a invariante da fase é escrita assim, literalmente:
/// <c>Encode(prefixoFinal).Count + Encode(sufixoFinal).Count + MarkerTokens + BosEosTokens +
/// ReservedCompletionTokens ≤ ContextTokens</c>. Somá-los cedo esconderia qual parcela estourou.
/// </remarks>
/// <param name="MarkerTokens">Marcadores do formato (por exemplo os três tokens FIM do Qwen).</param>
/// <param name="BosEosTokens">Tokens de início/fim que o runtime acrescenta por conta própria.</param>
/// <param name="ReservedCompletionTokens">Reserva intocável para a resposta do modelo.</param>
public readonly record struct AiPromptFormatCost(int MarkerTokens, int BosEosTokens, int ReservedCompletionTokens)
{
    /// <summary>Custo do formato FIM do Qwen Coder: três marcadores, sem BOS/EOS explícito.</summary>
    public static AiPromptFormatCost QwenFim(int reservedCompletionTokens) => new(3, 0, reservedCompletionTokens);

    /// <summary>Soma que o orçamento desconta antes dos fatos e da janela.</summary>
    public int OverheadTokens => MarkerTokens + BosEosTokens;
}
