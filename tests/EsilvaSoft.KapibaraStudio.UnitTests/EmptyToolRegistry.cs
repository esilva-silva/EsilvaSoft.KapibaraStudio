using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class EmptyToolRegistry : IAgentToolRegistry
{
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [];
    public IReadOnlyList<AgentToolDescriptor> GetChannelDescriptors() => [];
    public AgentToolDescriptor? FindDescriptor(string? name) => null;
    public string? GetInputSchemaJson(string? name) => "{}";
    public string? GetOutputSchemaJson(string? name) => "{}";
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new AssertionException("Nenhuma tool deve ser invocada.");
}
