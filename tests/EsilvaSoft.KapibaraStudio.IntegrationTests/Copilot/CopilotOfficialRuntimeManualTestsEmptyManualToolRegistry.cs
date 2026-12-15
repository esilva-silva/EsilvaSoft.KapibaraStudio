#pragma warning disable GHCP001
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotOfficialRuntimeManualTestsEmptyManualToolRegistry : IAgentToolRegistry
{
    public IReadOnlyList<AgentToolDescriptor> GetDescriptors() => [];
    public AgentToolDescriptor? FindDescriptor(string? name) => null;
    public string? GetInputSchemaJson(string? name) => null;
    public string? GetOutputSchemaJson(string? name) => null;
    public Task<AgentToolInvocationResult> InvokeAsync(AgentPrincipal? principal, AgentInvocationContext? invocationContext,
        AgentOutputDestination? destination, AgentOutputDataScope? outputDataScope, string? name, string? argumentsJson,
        CancellationToken cancellationToken = default) => throw new InvalidOperationException("No product tools are allowed in this manual cancellation test.");
}
#pragma warning restore GHCP001
