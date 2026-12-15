using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Checks that Copilot tool requests still pass through AgentRuntime's trusted binding and registry.</summary>
[TestFixture]
[Category("Unit")]
public sealed class CopilotProductToolRuntimeTests
{
    internal const string ToolName = "get_workspace_context";
    internal const string ToolPayload = "{\"context\":\"synthetic workspace\"}";

    [Test]
    public async Task FakeCopilotRuntimeRegistersActiveBufferProposalInProductionDesktopStore()
    {
        var headless = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiTestApp).Assembly);
        await headless.Dispatch(async () =>
        {
            const string original = "db.syntheticItems.find({}).limit(10);\n";
            using var workspaceContext = new WorkspaceTestContext();
            var store = new AgentEditProposalStore();
            var workspaceSource = new DesktopAgentWorkspaceContextSource();
            using var workspace = new WorkspaceViewModel(workspaceContext.Workspace, workspaceContext.Repository,
                agentWorkspaceContext: workspaceSource, agentEditProposals: store);
            await workspace.InitializeAsync();
            var originTab = workspace.ActiveTab!;
            originTab.Text = original; // Deliberately unsaved: the proposal must use the editor buffer, not disk.
            var workspaceContextSnapshot = workspace.CaptureWorkspace();
            var tabId = originTab.Id.ToString("N");
            Assert.Multiple(() =>
            {
                Assert.That(workspaceContextSnapshot.TabId, Is.EqualTo(tabId));
                Assert.That(workspaceContextSnapshot.BufferText, Is.EqualTo(original));
                Assert.That(originTab.FilePath, Is.Null.Or.Empty);
            });
            var providerId = CopilotSubscriptionAgentProvider.Id;
            var permissions = AgentProviderPermissions.Default(providerId) with
            {
                ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
                EnabledReadTools = [],
                DataSending = new AgentDataSendingPermissions { ActiveFile = true },
                EditProposals = new AgentEditProposalPermissions { ActiveFile = true, OtherWorkspaceFiles = false },
                Workspace = new AgentWorkspacePermissions { UseFilesFolder = false }
            };
            var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, permissions,
                new AgentPlatformFacts(HasWorkspaceFolder: false, ProductToolsAvailable: true, NativeToolsAvailable: false));
            Assert.That(plan.ProductTools, Is.EqualTo([AgentToolRegistry.ProposeFileEditToolName]));

            var nativeScopes = new AgentNativeChatTurnScopeRegistry();
            var policy = new EmptyPolicyProvider();
            var authority = new SessionPrincipalAuthority();
            var audit = new MemoryAuditRepository();
            var registry = new AgentToolRegistry(new CopilotProductToolRuntimeTestEmptyProfiles(), policy, new AgentPermissionEvaluator(policy), audit,
                exposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata),
                principalAuthority: authority,
                sessionTools: new AgentSessionToolPorts(new AgentMcpSessionRegistry())
                {
                    NativeChatTurnScopes = nativeScopes,
                    WorkspaceContext = workspaceSource,
                    ProposalSink = store
                },
                copilotExposure: AgentToolExposure.Through(AgentToolExposureStage.Metadata));
            Assert.That(registry.FindInProcessDescriptor(providerId, AgentToolRegistry.ProposeFileEditToolName), Is.Not.Null);

            var principal = new AgentPrincipal(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 1);
            var binding = new SessionToolBinding(principal, deny: false);
            await using var sessionStore = new MemoryProductToolStorage(persistent: false);
            var provider = new SessionProvider(registry, sessionStore, editProposalToolRequest: true);
            await using var runtime = new AgentRuntime([provider], toolRegistry: registry, toolBindings: binding,
                principalAuthority: authority, nativeChatTurnScopes: nativeScopes);
            string? providerSessionId = null;
            var sessionId = await runtime.StartSessionAsync(new AgentSessionOptions(provider.ProviderId, "fake-model")
            {
                PersistProviderSession = false,
                ProviderSessionObserver = update =>
                {
                    if (update.Change == AgentProviderSessionChange.Established)
                        providerSessionId = update.ProviderSessionId;
                }
            }, CancellationToken.None);
            try
            {
                var conversationId = Guid.NewGuid();
                var request = new AgentTurnRequest(AgentTurnId.New(), "Use the only planned product tool for this synthetic query.",
                    tabId, workspaceContextSnapshot.DocumentVersion ?? 0)
                {
                    Plan = plan,
                    Permissions = permissions,
                    WorkspaceContext = workspaceContextSnapshot,
                    ConversationId = conversationId,
                    Attachments = [new AgentContextAttachment(AgentAttachmentKind.ActiveFile, workspaceContextSnapshot.ActiveFileName!, null,
                        original, System.Text.Encoding.UTF8.GetByteCount(original),
                        Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(original))))]
                };
                var events = new List<AgentEvent>();
                await foreach (var item in runtime.RunTurnAsync(sessionId, request, CancellationToken.None)) events.Add(item);

                var proposals = store.ForConversation(conversationId);
                Assert.That(proposals, Has.Count.EqualTo(1), string.Join(" | ", events.Select(item => $"{item.Kind}:{item.ErrorCode}")));
                var proposal = proposals.Single().Proposal;
                Assert.Multiple(() =>
                {
                    Assert.That(proposal.TargetPath, Is.Null);
                    Assert.That(proposal.TabId, Is.EqualTo(tabId));
                    Assert.That(proposal.TabId, Is.EqualTo(originTab.Id.ToString("N")), "The proposal remains anchored to the originating active editor tab.");
                    Assert.That(proposal.OriginalText, Is.EqualTo(original));
                    Assert.That(proposal.ProposedText, Is.EqualTo("db.syntheticItems.find({}).limit(5);\n"));
                    Assert.That(proposals.Single().Status, Is.EqualTo(AgentEditProposalStatus.Registered));
                    Assert.That(originTab.Text, Is.EqualTo(original), "Registering a proposal does not apply it to the editor.");
                    Assert.That(binding.Resolutions, Is.GreaterThanOrEqualTo(1), "The planned proposal call is bound to the internal principal.");
                    Assert.That(nativeScopes.Find(Guid.ParseExact(sessionId.Value, "N"), Guid.ParseExact(request.TurnId.Value, "N")), Is.Null,
                        "The exact Copilot session/turn scope is removed when the runtime turn ends.");
                    Assert.That(events.Any(item => item.Kind == AgentEventKind.ToolCompleted &&
                        item.ToolName == AgentToolRegistry.ProposeFileEditToolName && item.ToolStatus == AgentToolResultStatus.Succeeded), Is.True);
                    Assert.That(events.Any(item => item.Kind == AgentEventKind.TaskCompleted), Is.True);
                });
            }
            finally
            {
                await runtime.CloseSessionAsync(sessionId, CancellationToken.None);
                if (providerSessionId is { } nativeId)
                    await runtime.DeleteProviderSessionAsync(provider.ProviderId, nativeId, CancellationToken.None);
            }
            return true;
        }, CancellationToken.None);
    }

    [TestCase(false, "success", 1, null, "Succeeded")]
    [TestCase(true, "denied", 0, null, "Denied")]
    [TestCase(false, "denied", 1, "ConfirmationRejected", "Denied")]
    [TestCase(false, "denied", 1, "ConfirmationExpired", "Denied")]
    [TestCase(false, "failure", 1, "ConfirmationUnavailable", "Failed")]
    [TestCase(false, "failure", 1, "ExecutionFailed", "Failed")]
    [TestCase(false, "denied", 1, "ToolCallLimitExceeded", "Denied")]
    [TestCase(false, "failure", 1, "FileCreatedAuditIncomplete", "OutcomeUnknown")]
    public async Task ProductToolResultPassesThroughRuntimeBindingAndRegistry(
        bool denyBinding, string expectedResultType, int expectedInvocations, string? registryErrorCode,
        string expectedStatus)
    {
        await using var sessionStore = new MemoryProductToolStorage(persistent: true);
        var registry = new CopilotProductToolRuntimeTestSessionToolRegistry(registryErrorCode);
        var principal = new AgentPrincipal(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 1);
        var binding = new SessionToolBinding(principal, denyBinding);
        var authority = new SessionPrincipalAuthority();
        var provider = new SessionProvider(registry, sessionStore);
        await using var runtime = new AgentRuntime([provider], toolRegistry: registry,
            toolBindings: binding, principalAuthority: authority);
        var sessionId = await runtime.StartSessionAsync(new AgentSessionOptions(provider.ProviderId, "fake-model")
        {
            ReservedProviderSessionId = Guid.NewGuid().ToString("D"),
            PersistProviderSession = true,
        }, CancellationToken.None);
        var request = new AgentTurnRequest(AgentTurnId.New(), "Leia o contexto autorizado", "tab-test", 1)
        {
            Plan = new AgentTurnPlan(AgentOperationMode.Agent, [], [], [], [ToolName],
                AgentProposalHandling.Disabled, false, AgentConfirmationCategories.WorkspaceContextRead),
        };

        var events = new List<AgentEvent>();
        await foreach (var item in runtime.RunTurnAsync(sessionId, request, CancellationToken.None)) events.Add(item);

        var responses = provider.Client.Sessions.Single().Responses;
        Assert.That(responses, Has.Count.EqualTo(1));
        var result = responses.Single().Result;
        Assert.Multiple(() =>
        {
            Assert.That(events.Any(item => item.Kind == AgentEventKind.ToolRequested && item.ToolName == ToolName), Is.True);
            Assert.That(events.Any(item => item.Kind == AgentEventKind.TaskCompleted), Is.True);
            Assert.That(events.Single(item => item.Kind is AgentEventKind.ToolCompleted or AgentEventKind.ToolFailed)
                .ToolStatus?.ToString(), Is.EqualTo(expectedStatus));
            Assert.That(registry.Invocations, Is.EqualTo(expectedInvocations));
            Assert.That(binding.Resolutions, Is.GreaterThanOrEqualTo(1));
            Assert.That(result.ResultType, Is.EqualTo(expectedResultType));
            if (!denyBinding && registryErrorCode is null)
            {
                Assert.That(result.TextResultForLlm, Is.EqualTo(ToolPayload));
                Assert.That(registry.LastDestination, Is.EqualTo(AgentOutputDestination.ProviderExternal(provider.ProviderId)));
                Assert.That(registry.LastPrincipal, Is.EqualTo(principal));
            }
        });
    }

}
