using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatEval;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// Announces the query tools and the metadata sources with the product's descriptors and schemas (each case's plan picks
/// its own); the provider never invokes handlers.
/// </summary>
internal sealed class ToolFormatAnnounceOnlyRegistry : IAgentToolRegistry
{
    private readonly AgentToolDescriptor[] _tools = [.. RegistryTools.Select(name =>
        AgentToolCatalog.InProcessDescriptor(name) ?? throw new InvalidDataException("Descritor de tool ausente: " + name))];

    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => _tools;
    public IReadOnlyList<AgentToolDescriptor> GetInProcessDescriptors(string providerId) => providerId == LocalAgentProvider.Id ? _tools : [];
    public AgentToolDescriptor? FindDescriptor(string? name) => _tools.FirstOrDefault(tool => tool.Name == name);
    public string? GetInputSchemaJson(string? name) => name is null || FindDescriptor(name) is null ? null : AgentToolCatalog.InProcessInputSchemaJson(name);
    public string? GetInProcessInputSchemaJson(string providerId, string? name) => providerId == LocalAgentProvider.Id ? GetInputSchemaJson(name) : null;
    public string? GetOutputSchemaJson(string? name) => null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination, AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("A avaliação responde às tools pela execução sintética do caso.");
}
