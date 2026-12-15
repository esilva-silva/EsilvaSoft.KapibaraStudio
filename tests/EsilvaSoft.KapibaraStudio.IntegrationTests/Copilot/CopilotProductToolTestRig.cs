using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

/// <summary>Production registry over synthetic context and memory sources for explicit official SDK checks.</summary>
internal sealed class CopilotProductToolTestRig : IDisposable
{
    private readonly SyntheticDirectory _directory = new();
    public string WorkspaceFolder => _directory.Path;
    public ConnectionProfile Profile { get; } = ConnectionProfile.Create("Synthetic profile", "mongodb://synthetic.invalid:27017")
        with { SourceGenerationId = Guid.NewGuid() };
    public AgentSessionPolicyMap Policies { get; } = new();
    public AgentSessionMemoryAudit Audit { get; } = new();
    public AgentNativeChatTurnScopeRegistry NativeChatScopes { get; } = new();
    public AgentToolRegistry Registry { get; }
    public AgentSessionConfirmationFake Confirmation { get; } = new();

    public CopilotProductToolTestRig(IMongoMetadataSource? metadata = null, IAgentMongoFindSource? find = null,
        IAgentMongoCountSource? count = null, IAgentMongoDistinctSource? distinct = null,
        IAgentMongoExplainSource? explain = null)
    {
        Registry = new AgentToolRegistry(new FixedProfiles(Profile), Policies, new AgentPermissionEvaluator(Policies), Audit,
            metadata: metadata ?? new AgentSessionMetadataProbeFake(), find: find, count: count, distinct: distinct, explain: explain,
            exposure: AgentToolExposure.Through(find is null ? AgentToolExposureStage.Metadata : AgentToolExposureStage.DerivedReads),
            principalAuthority: new TestAgentPrincipalAuthority(), indexes: new AgentSessionIndexesFake(),
            sessionTools: new AgentSessionToolPorts(new AgentMcpSessionRegistry())
            {
                MetadataCache = new AgentSessionMetadataCacheFake(), LearnedSchemas = new AgentSessionLearnedSchemaFake(),
                WorkspaceContext = new AgentSessionWorkspaceFake { Context = new AgentWorkspaceContext(DateTimeOffset.UtcNow, WorkspaceFolder) },
                NativeChatTurnScopes = NativeChatScopes, ProposalSink = new AgentSessionProposalSinkFake(), ConfirmationPrompt = Confirmation,
                FileCreator = new EsilvaSoft.KapibaraStudio.SystemAdapters.LocalAgentWorkspaceFileCreator(),
                PathProbe = new EsilvaSoft.KapibaraStudio.SystemAdapters.LocalAgentWorkspacePathProbe()
            });
    }

    public void Dispose() => _directory.Dispose();
}
