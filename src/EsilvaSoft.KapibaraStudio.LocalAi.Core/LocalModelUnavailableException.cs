namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>The local model cannot serve this request. Messages never contain editor text or raw native errors with prompts.</summary>
public class LocalModelUnavailableException : InvalidOperationException
{
    public LocalModelUnavailableException() { }
    public LocalModelUnavailableException(string message) : base(message) { }
    public LocalModelUnavailableException(string message, Exception? innerException) : base(message, innerException) { }

    /// <summary>
    /// Motivo tipado; <see cref="LocalModelUnavailableReason.Unspecified"/> quando não classificado. Nome distinto de
    /// <c>Reason</c> porque <c>AiProviderUnavailableException</c> já usa esse nome para o texto do provider.
    /// </summary>
    public LocalModelUnavailableReason UnavailableReason { get; init; }

    /// <summary>
    /// Instante em que a recusa temporária expira, quando <see cref="UnavailableReason"/> é
    /// <see cref="LocalModelUnavailableReason.Cooldown"/> (ou quando esta falha acabou de iniciar um cooldown).
    /// Em UTC, comparável ao <c>TimeProvider</c> de quem exibe o tempo restante; nulo nos demais motivos.
    /// </summary>
    public DateTimeOffset? RetryAfter { get; init; }
}
