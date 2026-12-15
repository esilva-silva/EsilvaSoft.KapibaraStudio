using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Testing;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class TrackingRegistry(AgentToolRegistry inner) : IAgentToolRegistry
{
    public ConcurrentDictionary<string, AgentToolInvocationResult> Results { get; } = new(StringComparer.Ordinal);
    public ConcurrentDictionary<string, string> Arguments { get; } = new(StringComparer.Ordinal);
    private int _invocations;
    public int Invocations => Volatile.Read(ref _invocations);
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => inner.GetDescriptors();
    public AgentToolDescriptor? FindDescriptor(string? name) => inner.FindDescriptor(name);
    public AgentToolDescriptor? FindInProcessDescriptor(string providerId, string? name) => inner.FindInProcessDescriptor(providerId, name);
    public string? GetInputSchemaJson(string? name) => inner.GetInputSchemaJson(name);
    public string? GetInProcessInputSchemaJson(string providerId, string? name) => inner.GetInProcessInputSchemaJson(providerId, name);
    public string? GetOutputSchemaJson(string? name) => inner.GetOutputSchemaJson(name);
    public async Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? context,
        AgentOutputDestination? destination, AgentOutputDataScope? outputScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _invocations);
        Assert.That(Arguments.TryAdd(name!, argumentsJson!), Is.True);
        var result = await inner.InvokeAsync(principal, context, destination, outputScope, name, argumentsJson, cancellationToken);
        Assert.That(Results.TryAdd(name!, result), Is.True, "Every synthetic tool dispatches once.");
        return result;
    }
}
