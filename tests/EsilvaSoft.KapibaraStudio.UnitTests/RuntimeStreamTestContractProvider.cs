using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Adapter double declaring the additive members of <see cref="IAgentSession"/>.</summary>
internal sealed class RuntimeStreamTestContractProvider(
    Func<AgentTurnRequest, IAsyncEnumerable<AgentProviderEvent>> script,
    IReadOnlyCollection<string>? observable = null,
    IReadOnlyCollection<string>? errorCodes = null,
    Func<AgentTurnId, AgentTurnCancellationReport>? report = null) : IAgentProvider
{
    public string ProviderId => "contract";

    public RuntimeStreamTestContractSession? Session { get; private set; }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        Session = new RuntimeStreamTestContractSession(script, observable ?? [], errorCodes ?? [], report);
        return Task.FromResult<IAgentSession>(Session);
    }
}
