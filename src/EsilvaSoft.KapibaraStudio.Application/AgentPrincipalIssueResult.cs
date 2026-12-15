using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Outcome of issuing a principal. A principal exists only for <see cref="AgentPrincipalIssueStatus.Issued"/>;
/// every other status is fail-closed and carries no channel secret or persisted text.
/// </summary>
public sealed class AgentPrincipalIssueResult
{
    private AgentPrincipalIssueResult(AgentPrincipalIssueStatus status, AgentPrincipal? principal,
        SecretStoreFailureCode? failureCode)
    {
        Status = status;
        Principal = principal;
        FailureCode = failureCode;
    }

    public AgentPrincipalIssueStatus Status { get; }
    public AgentPrincipal? Principal { get; }
    public SecretStoreFailureCode? FailureCode { get; }
    public bool IsIssued => Status == AgentPrincipalIssueStatus.Issued;

    public static AgentPrincipalIssueResult Issued(AgentPrincipal principal) =>
        new(AgentPrincipalIssueStatus.Issued, principal ?? throw new ArgumentNullException(nameof(principal)), null);

    public static AgentPrincipalIssueResult Denied(AgentPrincipalIssueStatus status,
        SecretStoreFailureCode? failureCode = null) =>
        status == AgentPrincipalIssueStatus.Issued
            ? throw new ArgumentOutOfRangeException(nameof(status))
            : new(status, null, failureCode);
}
