using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.ClaudeCode;

internal sealed class ClaudeCodeMemoryChannelProvisioner(Guid conversation) : IAgentMcpChannelProvisioner
{
    public bool ProductToolsAvailable { get; init; } = true;
    public AgentMcpChannelStatus OpenStatus { get; init; } = AgentMcpChannelStatus.Ready;
    public AgentMcpChannelStatus UpdateStatus { get; set; } = AgentMcpChannelStatus.Ready;
    public bool DelayOpen { get; init; }
    public TaskCompletionSource OpenStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseOpen { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public AgentMcpChannelHandle Handle { get; } = new(Guid.NewGuid(), ClaudeCodeAgentProvider.Id, conversation);
    public McpServerLaunchSpec Launch { get; } = new(McpServerLaunchSpec.DefaultServerName,
        Path.Combine(MemoryClaudeCodeSystem.Root, "mcp proxy", "proxy"), ["--channel", "public-channel-id"]);
    public int OpenCalls { get; private set; }
    public string? OpenedProvider { get; private set; }
    public Guid OpenedConversation { get; private set; }
    public List<(AgentMcpChannelHandle Handle, AgentTurnPlan Plan, AgentProviderPermissions Permissions, AgentWorkspaceContext? Workspace)> Updates { get; } = [];
    public List<AgentMcpChannelHandle> Closed { get; } = [];
    public List<CancellationToken> CloseTokens { get; } = [];

    public async Task<AgentMcpChannelProvisioning> OpenSessionAsync(string providerId, Guid conversationId, CancellationToken cancellationToken = default)
    {
        OpenCalls++;
        OpenedProvider = providerId;
        OpenedConversation = conversationId;
        OpenStarted.TrySetResult();
        if (DelayOpen) await ReleaseOpen.Task;
        return OpenStatus == AgentMcpChannelStatus.Ready
            ? new AgentMcpChannelProvisioning(OpenStatus, Handle, Launch)
            : new AgentMcpChannelProvisioning(OpenStatus);
    }

    public Task<AgentMcpChannelStatus> UpdateTurnAsync(AgentMcpChannelHandle handle, AgentTurnPlan plan,
        AgentProviderPermissions permissions, CancellationToken cancellationToken = default) =>
        UpdateTurnAsync(handle, plan, permissions, null, cancellationToken);

    public Task<AgentMcpChannelStatus> UpdateTurnAsync(AgentMcpChannelHandle handle, AgentTurnPlan plan,
        AgentProviderPermissions permissions, AgentWorkspaceContext? workspaceContext, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Updates.Add((handle, plan, permissions, workspaceContext));
        return Task.FromResult(UpdateStatus);
    }

    public Task CloseSessionAsync(AgentMcpChannelHandle handle, CancellationToken cancellationToken = default)
    {
        Closed.Add(handle);
        CloseTokens.Add(cancellationToken);
        return Task.CompletedTask;
    }
}
