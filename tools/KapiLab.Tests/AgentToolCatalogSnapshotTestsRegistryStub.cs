using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentToolCatalogSnapshotTestsRegistryStub : IAgentToolRegistry
{
    public string? InputSchema { get; set; } = "{\"type\":\"object\"}";
    public string OutputSchema { get; set; } = "{\"type\":\"string\"}";
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [];
    public IReadOnlyList<AgentToolDescriptor> GetInProcessDescriptors(string providerId) =>
        providerId == "local" ? [Tool("local_tool")] : [];
    public IReadOnlyList<AgentToolDescriptor> GetSessionChannelDescriptors(string providerId) =>
        providerId == "claude-code" ? [Tool("approve"), Tool("channel_tool")] : [];
    public string? GetSessionChannelInputSchemaJson(string providerId, string? name) =>
        providerId == "claude-code" && name == "channel_tool" ? InputSchema : null;
    public string? GetSessionChannelOutputSchemaJson(string providerId, string? name) =>
        providerId == "claude-code" && name == "channel_tool" ? "{\"type\":\"null\"}" : null;
    public AgentToolDescriptor? FindDescriptor(string? name) => null;
    public string? GetInputSchemaJson(string? name) => null;
    public string? GetInProcessInputSchemaJson(string providerId, string? name) =>
        providerId == "local" && name == "local_tool" ? InputSchema : null;
    public string? GetInProcessOutputSchemaJson(string providerId, string? name) =>
        providerId == "local" && name == "local_tool" ? OutputSchema : null;
    public string? GetOutputSchemaJson(string? name) => null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    private static AgentToolDescriptor Tool(string name) => new(name, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]);
}
