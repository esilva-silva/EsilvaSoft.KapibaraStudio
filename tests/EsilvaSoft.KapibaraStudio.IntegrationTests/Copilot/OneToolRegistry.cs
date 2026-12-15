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

internal sealed class OneToolRegistry(string toolName) : IAgentToolRegistry
{
    private readonly AgentToolDescriptor _descriptor = new(toolName, 1, AgentToolRisk.ReadOnly,
        [AgentPermission.ReadMetadata]);

    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [_descriptor];
    public AgentToolDescriptor? FindDescriptor(string? name) => string.Equals(name, toolName, StringComparison.Ordinal)
        ? _descriptor : null;
    public AgentToolDescriptor? FindInProcessDescriptor(string providerId, string? name) =>
        providerId == AgentProviderIds.GitHubCopilotSubscription ? FindDescriptor(name) : null;
    public string? GetInputSchemaJson(string? name) => FindDescriptor(name) is null
        ? null : "{\"type\":\"object\",\"properties\":{},\"additionalProperties\":false}";
    public string? GetInProcessInputSchemaJson(string providerId, string? name) =>
        FindInProcessDescriptor(providerId, name) is null ? null : "{\"type\":\"object\",\"properties\":{},\"additionalProperties\":false}";
    public string? GetOutputSchemaJson(string? name) => FindDescriptor(name) is null
        ? null : "{\"type\":\"object\",\"properties\":{}}";
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new InvalidOperationException(
            "The product tool registry is not invoked directly by the Copilot adapter.");
}
