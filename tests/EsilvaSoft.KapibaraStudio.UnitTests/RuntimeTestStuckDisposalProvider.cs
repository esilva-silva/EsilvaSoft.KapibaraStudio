using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeTestStuckDisposalProvider : IAgentProvider
{
    public string ProviderId => "stuck-dispose";

    public RuntimeTestStuckDisposalSession Session { get; } = new();

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(Session);
}
