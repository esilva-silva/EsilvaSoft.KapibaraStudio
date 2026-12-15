using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class LocalAgentPromptCaptureTestsRegistryStub : IAgentToolRegistry
{
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => GetInProcessDescriptors("local");
    public IReadOnlyList<AgentToolDescriptor> GetInProcessDescriptors(string providerId) =>
        providerId == "local" ? [new("get_indexes", 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata])] : [];
    public IReadOnlyList<AgentToolDescriptor> GetSessionChannelDescriptors(string providerId) => [];
    public AgentToolDescriptor? FindDescriptor(string? name) => GetDescriptors().FirstOrDefault(t => t.Name == name);
    public string? GetInputSchemaJson(string? name) => name == "get_indexes" ? "{\"type\":\"object\",\"properties\":{}}" : null;
    public string? GetInProcessInputSchemaJson(string providerId, string? name) => providerId == "local" ? GetInputSchemaJson(name) : null;
    public string? GetOutputSchemaJson(string? name) => null;
    public string? GetSessionChannelInputSchemaJson(string providerId, string? name) => null;
    public string? GetSessionChannelOutputSchemaJson(string providerId, string? name) => null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination, AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
