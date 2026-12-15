using System.Runtime.CompilerServices;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Por que um pedido à IA não produziu candidato. <see cref="None"/> só aparece em atualização bem-sucedida.</summary>
public enum AiCompletionFailure
{
    /// <summary>Sem falha.</summary>
    None = 0,

    /// <summary>O contexto tem segredo reconhecível ou marcador reservado; nada foi enviado ao modelo.</summary>
    Privacy,

    /// <summary>Nem o cabeçalho do contrato coube na janela do modelo (<see cref="AiPromptFailure.BudgetExhausted"/>).</summary>
    BudgetExhausted,

    /// <summary>O modelo local não pôde atender; <see cref="AiCompletionUpdate.Reason"/> diz qual linha da matriz de fallback.</summary>
    ModelUnavailable,

    /// <summary>Houve geração, mas o que sobrou depois da limpeza e da parada estrutural não serve ao editor.</summary>
    Rejected,

    /// <summary>
    /// O limite rígido de espera venceu sem nenhum texto aproveitável. Quando havia prévia parcial válida, o pedido
    /// termina em sucesso parcial (<see cref="AiCompletionCandidate.TimedOut"/>) e esta falha não aparece.
    /// </summary>
    Timeout,

    /// <summary>
    /// Uma prioridade mais alta (chat ou teste de modelo) tomou o lugar desta geração. Descarte silencioso: não é
    /// recusa do modelo nem erro do usuário, e a interface trata como um cancelamento — sem mensagem e sem lista.
    /// </summary>
    Preempted
}
