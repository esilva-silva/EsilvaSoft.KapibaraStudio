using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

/// <summary>Delegates to the real registry and records which tools actually reached it.</summary>
internal sealed class ObservedRegistry(IAgentToolRegistry inner) : IAgentToolRegistry
{
    private readonly ConcurrentQueue<string> _invoked = new();

    public IReadOnlyList<string> Invoked => [.. _invoked];

    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => inner.GetDescriptors();

    public AgentToolDescriptor? FindDescriptor(string? name) => inner.FindDescriptor(name);

    public string? GetInputSchemaJson(string? name) => inner.GetInputSchemaJson(name);

    public string? GetOutputSchemaJson(string? name) => inner.GetOutputSchemaJson(name);

    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default)
    {
        _invoked.Enqueue(name ?? string.Empty);
        return inner.InvokeAsync(principal, invocationContext, destination, outputDataScope, name, argumentsJson,
            cancellationToken);
    }
}
