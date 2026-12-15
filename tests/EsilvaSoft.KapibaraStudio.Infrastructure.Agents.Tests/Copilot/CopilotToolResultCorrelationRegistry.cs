using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotToolResultCorrelationRegistry(string toolName) : IAgentToolRegistry
{
    private readonly string _toolName = toolName;
    private readonly AgentToolDescriptor _descriptor = new(toolName, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]);
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [_descriptor];
    public AgentToolDescriptor? FindDescriptor(string? name) => name == _toolName ? _descriptor : null;
    public AgentToolDescriptor? FindInProcessDescriptor(string providerId, string? name) =>
        providerId == AgentProviderIds.GitHubCopilotSubscription ? FindDescriptor(name) : null;
    public string? GetInputSchemaJson(string? name) => FindDescriptor(name) is null ? null
        : "{\"type\":\"object\",\"additionalProperties\":false,\"properties\":{}}";
    public string? GetInProcessInputSchemaJson(string providerId, string? name) =>
        FindInProcessDescriptor(providerId, name) is null ? null : GetInputSchemaJson(name);
    public string? GetOutputSchemaJson(string? name) => null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination, AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new InvalidOperationException("The adapter must not invoke handlers directly.");
}
