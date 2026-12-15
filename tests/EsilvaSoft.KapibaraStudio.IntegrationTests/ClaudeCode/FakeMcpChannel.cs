using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;
using EsilvaSoft.KapibaraStudio.SystemAdapters.ClaudeCode;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.ClaudeCode;

/// <summary>Provisionador falso: registra aberturas, vínculos de plano e revogações; nunca inicia broker nem proxy.</summary>
internal sealed class FakeMcpChannel(string root) : IAgentMcpChannelProvisioner
{
    private readonly Lock _gate = new();
    private readonly List<(AgentMcpChannelHandle Handle, AgentTurnPlan Plan)> _updates = [];
    private readonly List<AgentMcpChannelHandle> _closed = [];
    private readonly List<Guid> _conversations = [];

    public bool Available { get; init; } = true;

    public AgentMcpChannelStatus OpenStatus { get; init; } = AgentMcpChannelStatus.Ready;

    public AgentMcpChannelStatus UpdateStatus { get; set; } = AgentMcpChannelStatus.Ready;

    public bool ThrowOnOpen { get; init; }

    public McpServerLaunchSpec Launch { get; } = new(McpServerLaunchSpec.DefaultServerName,
        Path.Combine(root, "mcp", OperatingSystem.IsWindows() ? "EsilvaSoft.KapibaraStudio.McpServer.exe" : "EsilvaSoft.KapibaraStudio.McpServer"),
        ["--stdio", "--workspace-id", Guid.NewGuid().ToString("D"), "--channel-id", Guid.NewGuid().ToString("D")]);

    public int Opened { get; private set; }

    public IReadOnlyList<Guid> OpenedConversations
    {
        get
        {
            lock (_gate)
            {
                return [.. _conversations];
            }
        }
    }

    public IReadOnlyList<(AgentMcpChannelHandle Handle, AgentTurnPlan Plan)> Updates
    {
        get
        {
            lock (_gate)
            {
                return [.. _updates];
            }
        }
    }

    public IReadOnlyList<AgentMcpChannelHandle> Closed
    {
        get
        {
            lock (_gate)
            {
                return [.. _closed];
            }
        }
    }

    public bool ProductToolsAvailable => Available;

    public Task<AgentMcpChannelProvisioning> OpenSessionAsync(string providerId, Guid conversationId, CancellationToken cancellationToken = default)
    {
        if (ThrowOnOpen)
        {
            throw new IOException("broker falso indisponível");
        }

        lock (_gate)
        {
            Opened++;
            _conversations.Add(conversationId);
        }

        return Task.FromResult(OpenStatus == AgentMcpChannelStatus.Ready
            ? new AgentMcpChannelProvisioning(OpenStatus, new AgentMcpChannelHandle(Guid.NewGuid(), providerId, conversationId), Launch)
            : new AgentMcpChannelProvisioning(OpenStatus));
    }

    public Task<AgentMcpChannelStatus> UpdateTurnAsync(AgentMcpChannelHandle handle, AgentTurnPlan plan,
        AgentProviderPermissions permissions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(permissions);
        lock (_gate)
        {
            _updates.Add((handle, plan));
        }

        return Task.FromResult(UpdateStatus);
    }

    public Task CloseSessionAsync(AgentMcpChannelHandle handle, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _closed.Add(handle);
        }

        return Task.CompletedTask;
    }
}
