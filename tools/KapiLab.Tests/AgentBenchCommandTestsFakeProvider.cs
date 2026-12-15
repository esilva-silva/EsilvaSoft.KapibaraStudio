using System.CommandLine;
using System.Runtime.CompilerServices;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed class AgentBenchCommandTestsFakeProvider(Func<int?, AgentProviderEvent[]> steps) : IAgentProvider
{
    public string ProviderId => LocalAgentProvider.Id;
    public bool IsLocal => true;
    public List<int?> SeenSeeds { get; } = [];
    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(new AgentBenchCommandTestsSession(this));



    internal AgentProviderEvent[] GetSteps(int? seed) => steps(seed);
}
