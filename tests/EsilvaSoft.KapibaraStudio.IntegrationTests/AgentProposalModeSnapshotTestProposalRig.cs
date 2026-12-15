using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AgentProposalModeSnapshotTestProposalRig
{
    private readonly Guid _session = Guid.NewGuid();
    private readonly Guid _turn = Guid.NewGuid();
    private readonly AgentPrincipal _principal = new(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 1);
    private readonly AgentToolRegistry _registry;
    private readonly AgentSessionMetadataProbeFake _metadata = new();
    public int MetadataCalls => _metadata.Calls;

    private readonly string _provider;

    public AgentProposalModeSnapshotTestProposalRig(AgentOperationMode mode, Guid conversation, AgentEditProposalStore store, AgentWorkspaceContext snapshot,
        AgentTurnRequest? localTurn = null)
    {
        _provider = localTurn is null ? AgentProviderIds.GitHubCopilotSubscription : LocalAgentProvider.Id;
        var permissions = localTurn?.Permissions ?? AgentProviderPermissions.Default(_provider) with
        {
            ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            DataSending = new AgentDataSendingPermissions { ActiveFile = true },
            EditProposals = new AgentEditProposalPermissions { ActiveFile = true }
        };
        var plan = localTurn?.Plan ?? AgentModePolicy.Plan(mode, permissions, new AgentPlatformFacts(false, true, false));
        var scopes = new AgentNativeChatTurnScopeRegistry();
        Assert.That(scopes.Register(new(_session, _turn, _provider, plan, permissions, snapshot)
        {
            ConversationId = conversation,
            ActiveFileAttachmentResolved = localTurn is null || AgentActiveFileAttachmentAttestation.HasActiveFileAttachment(localTurn),
            ActiveFileAttachmentMatchesSnapshot = localTurn is null || AgentActiveFileAttachmentAttestation.MatchesCapturedBuffer(localTurn)
        }), Is.True);
        var policies = new AgentSessionPolicyMap();
        policies.Set(_principal.Id, 1, []);
        _registry = new AgentToolRegistry(new NoProfiles(), policies, new AgentPermissionEvaluator(policies),
            new AgentSessionMemoryAudit(), metadata: _metadata, principalAuthority: new TestAgentPrincipalAuthority(),
            exposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata),
            copilotExposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata),
            sessionTools: new(new AgentMcpSessionRegistry())
            {
                NativeChatTurnScopes = scopes, ProposalSink = store, WorkspaceContext = new AgentSessionWorkspaceFake(),
                ConfirmationPrompt = new AgentSessionConfirmationFake()
            });
    }

    public Task<AgentToolInvocationResult> InvokeAsync() =>
        InvokeAsync(JsonSerializer.Serialize(new { target = "active_buffer", new_content = AgentProposalModeSnapshotTestBufferHost.Proposed }));

    public Task<AgentToolInvocationResult> InvokeAsync(string arguments) => _registry.InvokeAsync(_principal,
        new AgentInvocationContext(_provider, null, _session, _turn),
        _provider == LocalAgentProvider.Id ? AgentOutputDestination.Local() : AgentOutputDestination.ProviderExternal(_provider),
        AgentToolOutputScopes.For(AgentToolRegistry.ProposeFileEditToolName), AgentToolRegistry.ProposeFileEditToolName,
        arguments);
}
