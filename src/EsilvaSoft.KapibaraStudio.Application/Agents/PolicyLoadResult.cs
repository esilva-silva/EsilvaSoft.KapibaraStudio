using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal readonly record struct PolicyLoadResult(
    AgentAuthorizationPolicySnapshot? Policy, AgentAuditDecisionReason DenialReason);
