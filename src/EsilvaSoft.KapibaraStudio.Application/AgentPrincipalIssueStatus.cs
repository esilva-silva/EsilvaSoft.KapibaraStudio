using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

public enum AgentPrincipalIssueStatus
{
    Issued,
    UnknownChannel,
    PendingEnrollment,
    Revoked,
    InvalidProof,
    CredentialStoreFailed,
    PolicyMissing,
    Corrupt
}
