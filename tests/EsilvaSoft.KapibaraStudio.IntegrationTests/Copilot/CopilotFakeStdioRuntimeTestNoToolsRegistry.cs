using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using System.Diagnostics;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotFakeStdioRuntimeTestNoToolsRegistry : IAgentToolRegistry
{
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [];
    public AgentToolDescriptor? FindDescriptor(string? name) => null;
    public string? GetInputSchemaJson(string? name) => null;
    public string? GetOutputSchemaJson(string? name) => null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination, AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new InvalidOperationException("No tools are expected in this contract test.");
}
