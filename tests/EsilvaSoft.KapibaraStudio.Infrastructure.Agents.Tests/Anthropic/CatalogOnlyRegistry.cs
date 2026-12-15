using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Anthropic;



/// <summary>Registry mínimo que só publica metadados; a execução não pertence ao adapter.</summary>
internal sealed class CatalogOnlyRegistry(params (string Name, string Schema)[] tools) : IAgentToolRegistry
{
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() =>
        [.. tools.Select(static tool => new AgentToolDescriptor(tool.Name, 1, AgentToolRisk.ReadOnly, [AgentPermission.ReadMetadata]))];

    public AgentToolDescriptor? FindDescriptor(string? name) => GetDescriptors().FirstOrDefault(d => d.Name == name);

    public string? GetInputSchemaJson(string? name) => tools.FirstOrDefault(tool => tool.Name == name).Schema;

    public string? GetOutputSchemaJson(string? name) => null;

    public Task<AgentToolInvocationResult> InvokeAsync(
        AgentPrincipal? principal, AgentInvocationContext? invocationContext, AgentOutputDestination? destination,
        AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("O adapter nunca executa tools diretamente.");
}
