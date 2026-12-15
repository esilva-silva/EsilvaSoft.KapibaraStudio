#pragma warning disable GHCP001
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using Avalonia.Headless;
using System.Text.Json;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotProductToolManualTestsSinglePolicyProvider : IAgentAuthorizationPolicyProvider
{
    private readonly Dictionary<Guid, AgentAuthorizationPolicySnapshot> _snapshots = [];
    public void Set(Guid principalId, long revision, IEnumerable<AgentPermissionGrant> grants) =>
        _snapshots[principalId] = AgentAuthorizationPolicySnapshot.Load(principalId,
            AgentAuthorizationPolicySnapshot.CurrentSchemaVersion, revision, grants);
    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken) =>
        Task.FromResult(_snapshots.GetValueOrDefault(principalId));
}
#pragma warning restore GHCP001
