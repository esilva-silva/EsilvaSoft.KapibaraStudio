using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CopilotConfirmationAuditBoundaryTestRig
{
    private readonly Guid _session = Guid.NewGuid();
    private readonly Guid _turn = Guid.NewGuid();
    private readonly AgentPrincipal _principal = new(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 191);
    private readonly AgentToolRegistry _registry;
    private readonly ConnectionProfile _profile = ConnectionProfile.Create("synthetic", "mongodb://localhost:27017")
        with { SourceGenerationId = Guid.NewGuid() };
    private readonly AgentSessionPolicyMap _policies = new();
    private readonly AgentOutputDestination _destination = AgentOutputDestination.ProviderExternal(AgentProviderIds.GitHubCopilotSubscription);
    public GatedAudit Audit { get; } = new();
    public ApprovedPrompt Prompt { get; } = new();
    public FindSource Source { get; } = new();

    public CopilotConfirmationAuditBoundaryTestRig(TimeSpan timeout)
    {
        var permissions = AgentProviderPermissions.Default(AgentProviderIds.GitHubCopilotSubscription) with
        {
            ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            EnabledReadTools = [AgentToolRegistry.GetIndexesToolName],
            ConnectionScope = AgentConnectionScope.Selected,
            SelectedConnectionIds = [_profile.Id],
            DataSending = new AgentDataSendingPermissions { MongoDocuments = true },
            ConfirmationCategories = AgentConfirmationCategories.MongoMetadataRead
        };
        var scopes = new AgentNativeChatTurnScopeRegistry();
        scopes.Register(new(_session, _turn, AgentProviderIds.GitHubCopilotSubscription,
            AgentModePolicy.Plan(AgentOperationMode.Agent, permissions, new AgentPlatformFacts(false, true, false)),
            permissions, null) { ConversationId = Guid.NewGuid() });
        RefreshGrants();
        _registry = new AgentToolRegistry(new Profiles(_profile), _policies, new AgentPermissionEvaluator(_policies),
            Audit, indexes: Source, exposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata), principalAuthority: new TestAgentPrincipalAuthority(),
            sessionTools: new(new AgentMcpSessionRegistry())
            {
                NativeChatTurnScopes = scopes, ConfirmationPrompt = Prompt, ApprovalTimeout = timeout
            }, copilotExposure: AgentToolExposure.Through(AgentToolExposureStage.LiteralQueries));
    }

    public void RefreshGrants() => _policies.Set(_principal.Id, 191,
    [
        Grant(AgentPermission.ReadMetadata)
    ]);

    private AgentPermissionGrant Grant(AgentPermission permission) => new(_principal.Id,
        AgentInvocationScope.ForTurn(_session, _turn), _profile.SourceGenerationId!.Value, permission,
        AgentNamespaceScope.ForCollection(_profile.Id, "app", "people"), _destination, AgentOutputDataScope.Metadata);

    public Task<AgentToolInvocationResult> InvokeAsync(CancellationToken token) => _registry.InvokeAsync(_principal,
        new(AgentProviderIds.GitHubCopilotSubscription, null, _session, _turn), _destination,
        AgentOutputDataScope.Metadata, AgentToolRegistry.GetIndexesToolName,
        JsonSerializer.Serialize(new { connectionId = _profile.Id, database = "app", collection = "people" }), token);
}
