using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentToolCatalogPlanSnapshotTestsRegistryStub : IAgentToolRegistry
{
    private static readonly string[] LocalTools = ["list_connections", "list_databases", "get_cached_schema", "propose_file_edit"];
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [];
    public IReadOnlyList<AgentToolDescriptor> GetInProcessDescriptors(string providerId) =>
        providerId == "local" ? LocalTools.Select(Tool).ToArray() : [];
    public IReadOnlyList<AgentToolDescriptor> GetSessionChannelDescriptors(string providerId) => [];
    public string? GetInProcessInputSchemaJson(string providerId, string? name) =>
        providerId == "local" && LocalTools.Contains(name, StringComparer.Ordinal) ? "{\"type\":\"object\"}" : null;
    public string? GetInProcessOutputSchemaJson(string providerId, string? name) =>
        providerId == "local" && LocalTools.Contains(name, StringComparer.Ordinal) ? "{\"type\":\"null\"}" : null;
    public string? GetInputSchemaJson(string? name) => null;
    public string? GetOutputSchemaJson(string? name) => null;
    public AgentToolDescriptor? FindDescriptor(string? name) => null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal,
        AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    private static AgentToolDescriptor Tool(string name) => new(name, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]);
}
