using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>Por que um pedido não produziu prompt. <see cref="None"/> só aparece em resultado bem-sucedido.</summary>
public enum AiPromptFailure
{
    /// <summary>Sem falha.</summary>
    None = 0,

    /// <summary>
    /// Nem o cabeçalho do contrato, sozinho e sem fatos nem janela do editor, cabe na janela do modelo. É um
    /// resultado, não uma exceção: o caminho normal do autocomplete apenas não oferece sugestão.
    /// </summary>
    BudgetExhausted
}
