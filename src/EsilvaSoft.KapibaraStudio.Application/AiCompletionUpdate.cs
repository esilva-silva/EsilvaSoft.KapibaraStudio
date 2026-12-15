using System.Runtime.CompilerServices;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Um passo do fluxo de geração: prévia parcial, candidato final ou recusa tipada.
/// </summary>
/// <remarks>
/// A sequência sempre termina em uma atualização com <see cref="IsFinal"/> verdadeiro — de sucesso ou de falha —,
/// exceto quando o chamador cancela, caso em que a enumeração propaga <see cref="OperationCanceledException"/> e o
/// runtime é interrompido pelo abandono do <c>await foreach</c>.
/// </remarks>
public sealed record AiCompletionUpdate
{
    private AiCompletionUpdate() { }

    /// <summary>Texto acumulado até aqui (prévia) ou o texto do candidato final; vazio em uma falha.</summary>
    public string Text { get; private init; } = "";

    /// <summary>Último passo da sequência.</summary>
    public bool IsFinal { get; private init; }

    /// <summary>Candidato final; nulo em prévia e em falha.</summary>
    public AiCompletionCandidate? Candidate { get; private init; }

    /// <summary>Motivo da recusa; <see cref="AiCompletionFailure.None"/> quando não houve.</summary>
    public AiCompletionFailure Failure { get; private init; }

    /// <summary>Mensagem pronta para a interface; nunca contém texto do editor nem erro nativo cru.</summary>
    public string Message { get; private init; } = "";

    /// <summary>Motivo tipado do serviço de modelo, quando a falha veio dele.</summary>
    public LocalModelUnavailableReason? Reason { get; private init; }

    /// <summary>Fim da janela de recusa, quando há uma.</summary>
    public DateTimeOffset? RetryAfter { get; private init; }

    /// <summary>
    /// O pedido está esperando a carga do modelo, e não a geração. É a linha "carga em andamento" da matriz de
    /// fallback: a interface mostra um indicador próprio ("Carregando modelo…") e <c>Esc</c> abandona a espera —
    /// a carga em si é do serviço de modelo, segue destacada e aproveita ao próximo pedido.
    /// </summary>
    public bool IsLoading { get; private init; }

    /// <summary>Atualização final com candidato.</summary>
    public bool Success => Candidate is not null;

    internal static AiCompletionUpdate Partial(string text) => new() { Text = text };

    internal static AiCompletionUpdate Loading() => new() { IsLoading = true };

    internal static AiCompletionUpdate Completed(AiCompletionCandidate candidate) =>
        new() { Text = candidate.Text, IsFinal = true, Candidate = candidate };

    internal static AiCompletionUpdate Failed(AiCompletionFailure failure, string message,
        LocalModelUnavailableReason? reason = null, DateTimeOffset? retryAfter = null) =>
        new() { IsFinal = true, Failure = failure, Message = message, Reason = reason, RetryAfter = retryAfter };
}
