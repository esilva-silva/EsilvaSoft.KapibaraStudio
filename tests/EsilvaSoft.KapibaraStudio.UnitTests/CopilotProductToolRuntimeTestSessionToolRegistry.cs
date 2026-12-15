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

internal sealed class CopilotProductToolRuntimeTestSessionToolRegistry(string? errorCode = null) : IAgentToolRegistry
{
    private static readonly AgentToolDescriptor Descriptor = new(CopilotProductToolRuntimeTests.ToolName, 1, AgentToolRisk.ReadOnly,
        [AgentPermission.ReadMetadata]);
    public int Invocations { get; private set; }
    public AgentPrincipal? LastPrincipal { get; private set; }
    public AgentOutputDestination? LastDestination { get; private set; }
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [Descriptor];
    public AgentToolDescriptor? FindDescriptor(string? name) => name == CopilotProductToolRuntimeTests.ToolName ? Descriptor : null;
    public AgentToolDescriptor? FindInProcessDescriptor(string providerId, string? name) =>
        providerId == CopilotSubscriptionAgentProvider.Id ? FindDescriptor(name) : null;
    public string? GetInputSchemaJson(string? name) => name == CopilotProductToolRuntimeTests.ToolName
        ? "{\"type\":\"object\",\"additionalProperties\":false,\"properties\":{\"scope\":{\"type\":\"string\"}}}" : null;
    public string? GetInProcessInputSchemaJson(string providerId, string? name) =>
        FindInProcessDescriptor(providerId, name) is null ? null
            : "{\"type\":\"object\",\"additionalProperties\":false,\"properties\":{\"scope\":{\"type\":\"string\"}}}";
    public string? GetOutputSchemaJson(string? name) => name == CopilotProductToolRuntimeTests.ToolName
        ? "{\"type\":\"object\",\"properties\":{\"context\":{\"type\":\"string\"}}}" : null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default)
    {
        Assert.That(name, Is.EqualTo(CopilotProductToolRuntimeTests.ToolName));
        Assert.That(argumentsJson, Does.Contain("active"));
        Invocations++;
        LastPrincipal = principal;
        LastDestination = destination;
        return Task.FromResult(errorCode is null
            ? AgentToolInvocationResult.Success(CopilotProductToolRuntimeTests.ToolPayload)
            : AgentToolInvocationResult.Failure(errorCode));
    }
}
