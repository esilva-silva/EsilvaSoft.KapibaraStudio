using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Testing.AgentWriteTestDoubles;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentToolRegistryWriteTestFixture
{
    public AgentToolRegistryWriteTestFixture(AgentToolExposure exposure, bool composeApprovals = true, bool composeSource = true,
        IAgentWriteApprovalPrompt? prompt = null, TimeSpan? approvalTimeout = null,
        IAgentAuditRepository? audit = null)
    {
        Profiles = new MutableProfiles(ConnectionProfile.Create("Escrita", "mongodb://localhost:27017") with
        {
            Id = AgentToolRegistryWriteTests.ConnectionId, SourceGenerationId = Guid.NewGuid()
        });
        Policies = new MutablePolicyProvider();
        Policies.Set(PrincipalId, 3,
        [
            .. AgentToolRegistryWriteTests.Grants(PrincipalId, Profiles.Profile, AgentOutputDestination.Local(), AgentPermission.InsertDocuments),
            .. AgentToolRegistryWriteTests.Grants(PrincipalId, Profiles.Profile, AgentOutputDestination.Local(), AgentPermission.UpdateDocuments),
            .. AgentToolRegistryWriteTests.Grants(PrincipalId, Profiles.Profile, AgentOutputDestination.Local(), AgentPermission.DeleteDocuments),
            .. AgentToolRegistryWriteTests.Grants(PrincipalId, Profiles.Profile, AgentOutputDestination.Local(), AgentPermission.CreateIndexes,
                AgentOutputDataScope.Metadata)
        ]);
        Audit = new ConcurrentMemoryAudit();
        Source = new FakeAgentWriteSource();
        Prompt = new ScriptedWritePrompt();
        Authority = new TestAgentPrincipalAuthority();
        Registry = new AgentToolRegistry(Profiles, Policies, new AgentPermissionEvaluator(Policies), audit ?? Audit,
            exposure: exposure, principalAuthority: Authority, write: composeSource ? Source : null,
            writeApprovals: composeApprovals
                ? new AgentWriteApprovalCoordinator(prompt ?? Prompt, approvalTimeout: approvalTimeout)
                : null);
    }

    public MutableProfiles Profiles { get; }
    public MutablePolicyProvider Policies { get; }
    public ConcurrentMemoryAudit Audit { get; }
    public FakeAgentWriteSource Source { get; }
    public ScriptedWritePrompt Prompt { get; }
    public TestAgentPrincipalAuthority Authority { get; }
    public AgentToolRegistry Registry { get; }
    public AgentPrincipal Principal { get; } = new(PrincipalId, AgentPrincipalOrigin.Internal, 3);

    public Task<AgentToolInvocationResult> InvokeAsync(string tool, string arguments,
        CancellationToken cancellationToken = default) =>
        Registry.InvokeAsync(Principal, AgentToolRegistryWriteTests.Context(), AgentOutputDestination.Local(),
            AgentToolOutputScopes.For(tool), tool, arguments, cancellationToken);
}
