namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Non-authorizing identity metadata for the invocation that carried a request.</summary>
public sealed class AgentInvocationContext
{
    internal AgentInvocationContext(string? providerId, Guid? clientId, Guid? sessionId, Guid? turnId)
    {
        if (providerId is { Length: > 64 } || providerId?.Any(char.IsControl) == true)
            throw new ArgumentException("O identificador do provider é inválido.", nameof(providerId));
        if (clientId == Guid.Empty || sessionId == Guid.Empty || turnId == Guid.Empty)
            throw new ArgumentException("Identificadores de invocação opcionais não podem ser vazios.");
        ProviderId = providerId;
        ClientId = clientId;
        SessionId = sessionId;
        TurnId = turnId;
    }

    public string? ProviderId { get; }
    public Guid? ClientId { get; }
    public Guid? SessionId { get; }
    public Guid? TurnId { get; }

    /// <summary>Smallest byte budget a tool answer can be asked to fit.</summary>
    public const int MinimumResultBudgetBytes = 256;

    /// <summary>Largest byte budget a tool answer can be asked to fit.</summary>
    public const int MaximumResultBudgetBytes = 65_536;

    /// <summary>
    /// Byte budget of the answer, already with the provider's envelope (<c>ToolBudget</c> of the v2 catalog); null when
    /// the provider asked none. A handler that honors it builds the answer to fit instead of letting it be cut later.
    /// </summary>
    public int? ResultBudgetBytes
    {
        get;
        init => field = value is null or (>= MinimumResultBudgetBytes and <= MaximumResultBudgetBytes)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value), "Orçamento de resposta de tool fora da faixa.");
    }
}
