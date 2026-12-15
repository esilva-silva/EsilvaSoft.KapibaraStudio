using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestMutablePolicies : IAgentAuthorizationPolicyProvider
{
    private volatile AgentAuthorizationPolicySnapshot? _policy;

    public void Set(Guid principalId, long revision, params AgentPermissionGrant[] grants) =>
        _policy = AgentAuthorizationPolicySnapshot.Load(principalId, AgentAuthorizationPolicySnapshot.CurrentSchemaVersion,
            revision, grants);

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken) =>
        Task.FromResult(_policy is { } policy && policy.PrincipalId == principalId ? policy : null);
}
