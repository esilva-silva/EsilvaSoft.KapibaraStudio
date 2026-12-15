using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentRuntimeDenyBoundaryTestsListConnectionsFixtureProvider(string toolName = "list_connections", string arguments = "{}") : IAgentProvider
{
    public string Arguments { get; set; } = arguments;
    public string ProviderId => LocalAgentProvider.Id;
    public bool IsLocal => true;
    public List<(string Name, string Arguments)> Requests { get; } = [];
    public List<AgentToolResult> Results { get; } = [];
    internal string ToolName { get; } = toolName;

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(new AgentRuntimeDenyBoundaryTestsListConnectionsFixtureSession(this));

}
