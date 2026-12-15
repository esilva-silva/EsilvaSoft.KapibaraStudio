using System.ClientModel.Primitives;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.OpenAi;


/// <summary>Registry double exposing descriptors and closed schemas only; the adapter must never invoke it.</summary>
internal sealed class FakeToolRegistry : IAgentToolRegistry
{
    public const string Schema =
        """{"$schema":"https://json-schema.org/draft/2020-12/schema","$id":"urn:fixture","type":"object","additionalProperties":false,"required":["database"],"properties":{"database":{"type":"string"}}}""";

    private readonly Dictionary<string, AgentToolDescriptor> _descriptors;

    public FakeToolRegistry(params string[] names) =>
        _descriptors = names.ToDictionary(static name => name,
            static name => new AgentToolDescriptor(name, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]),
            StringComparer.Ordinal);

    public int Invocations { get; private set; }

    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [.. _descriptors.Values];

    public AgentToolDescriptor? FindDescriptor(string? name) =>
        name is not null && _descriptors.TryGetValue(name, out var descriptor) ? descriptor : null;

    public string? GetInputSchemaJson(string? name) => FindDescriptor(name) is null ? null : Schema;

    public string? GetOutputSchemaJson(string? name) => null;

    public Task<AgentToolInvocationResult> InvokeAsync(
        AgentPrincipal? principal, AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson, CancellationToken cancellationToken = default)
    {
        Invocations++;
        throw new InvalidOperationException("O adapter não pode executar tools.");
    }
}
