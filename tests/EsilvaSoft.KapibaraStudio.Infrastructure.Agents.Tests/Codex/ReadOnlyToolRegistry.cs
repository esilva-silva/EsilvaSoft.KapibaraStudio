using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Codex;

internal sealed class ReadOnlyToolRegistry : IAgentToolRegistry
{
    private static readonly AgentToolDescriptor Descriptor = new("list_databases", 1, AgentToolRisk.ReadOnly,
        [AgentPermission.ReadMetadata]);

    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [Descriptor];
    public IReadOnlyList<AgentToolDescriptor> GetChannelDescriptors() => [Descriptor];
    public AgentToolDescriptor? FindDescriptor(string? name) => name == Descriptor.Name ? Descriptor : null;
    public string? GetInputSchemaJson(string? name) => name == Descriptor.Name
        ? "{\"type\":\"object\",\"properties\":{},\"required\":[],\"additionalProperties\":false}"
        : null;
    public string? GetOutputSchemaJson(string? name) => name == Descriptor.Name ? "{\"type\":\"object\"}" : null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination, AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
}
