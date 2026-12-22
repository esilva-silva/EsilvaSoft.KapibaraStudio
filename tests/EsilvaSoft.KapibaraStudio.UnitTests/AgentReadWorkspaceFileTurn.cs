using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.UnitTests.AgentReadWorkspaceFileTests;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>A native chat turn of a provider whose plan names the read.</summary>
internal sealed class AgentReadWorkspaceFileTurn : IDisposable
{
    private readonly AgentPrincipal _principal = new(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 1);
    private readonly Guid _session = Guid.NewGuid();
    private readonly Guid _turn = Guid.NewGuid();
    private readonly string _provider;

    public AgentReadWorkspaceFileTurn(string provider = Local, bool workspaceFiles = true, string? buffer = null, bool? attached = null)
    {
        _provider = provider;
        Rig = new AgentSessionToolsTestRig();
        var active = buffer is null ? null : Rig.WriteFile("app.js", "disco\n");
        var permissions = Permissions(provider, workspaceFiles);
        var context = new AgentWorkspaceContext(DateTimeOffset.UtcNow, Rig.WorkspaceFolder, active, active is null ? null : "app.js",
            active is null ? null : "tab-1", 1, buffer);
        var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, Permissions(Local, true),
            new AgentPlatformFacts(HasWorkspaceFolder: true, ProductToolsAvailable: true, NativeToolsAvailable: false));
        Rig.NativeChatScopes.Register(new AgentNativeChatTurnScope(_session, _turn, provider, plan, permissions, context)
        {
            ConversationId = Rig.ConversationId,
            ActiveFileAttachmentResolved = attached ?? false,
            ActiveFileAttachmentMatchesSnapshot = attached ?? false,
        });
    }

    public AgentSessionToolsTestRig Rig { get; }

    public Task<AgentToolInvocationResult> Invoke(string arguments) => Rig.Registry.InvokeAsync(_principal,
        new AgentInvocationContext(_provider, null, _session, _turn),
        _provider == Local ? AgentOutputDestination.Local() : AgentOutputDestination.ProviderExternal(_provider),
        AgentToolOutputScopes.For(Read), Read, arguments);

    public void Dispose() => Rig.Dispose();
}
