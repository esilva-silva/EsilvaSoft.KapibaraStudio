using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Proof, created only by the registry (internal constructor), that the single-use human approval bound to
/// <see cref="OperationHash"/> was consumed for this exact dispatch. It authorizes one send and is not a credential:
/// holding it does not bypass the source's own validation.
/// </summary>
public sealed class AgentMongoWriteApproval
{
    internal AgentMongoWriteApproval(Guid approvalId, string operationHash)
    {
        if (approvalId == Guid.Empty || operationHash is not { Length: 64 } ||
            !operationHash.All(c => char.IsAsciiDigit(c) || c is >= 'a' and <= 'f'))
            throw new ArgumentException("Aprovação de escrita inválida.");
        ApprovalId = approvalId;
        OperationHash = operationHash;
    }

    public Guid ApprovalId { get; }

    /// <summary>Lowercase hex SHA-256 of the canonical approved operation (in memory only; never persisted).</summary>
    public string OperationHash { get; }

    /// <summary>Always true: the type has no public constructor and the registry builds it only after consumption.</summary>
    public bool IsConsumed { get; } = true;
}
