#pragma warning disable GHCP001
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using Avalonia.Headless;
using System.Text.Json;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class CopilotProductToolManualTestsSyntheticWorkspaceToolRegistry : IAgentToolRegistry
{
    private static readonly AgentToolDescriptor Descriptor = new(CopilotProductToolManualTests.ToolName, 1, AgentToolRisk.ReadOnly,
        [AgentPermission.ReadMetadata]);
    public int Invocations { get; private set; }
    public AgentPrincipal? LastPrincipal { get; private set; }
    public AgentOutputDestination? LastDestination { get; private set; }
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [Descriptor];
    public AgentToolDescriptor? FindDescriptor(string? name) => name == CopilotProductToolManualTests.ToolName ? Descriptor : null;
    public string? GetInputSchemaJson(string? name) => name == CopilotProductToolManualTests.ToolName
        ? "{\"type\":\"object\",\"properties\":{\"scope\":{\"type\":\"string\"}},\"required\":[\"scope\"]}" : null;
    public string? GetOutputSchemaJson(string? name) => name == CopilotProductToolManualTests.ToolName
        ? "{\"type\":\"object\",\"properties\":{\"context\":{\"type\":\"string\"}}}" : null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default)
    {
        Assert.That(name, Is.EqualTo(CopilotProductToolManualTests.ToolName));
        Assert.That(argumentsJson, Does.Contain("active"));
        Invocations++;
        LastPrincipal = principal;
        LastDestination = destination;
        return Task.FromResult(AgentToolInvocationResult.Success(CopilotProductToolManualTests.ToolPayload));
    }
}
#pragma warning restore GHCP001
