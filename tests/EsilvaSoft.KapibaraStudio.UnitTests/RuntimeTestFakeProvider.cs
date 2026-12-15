using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeTestFakeProvider : IAgentProvider, IAgentProviderSessionCleanup
{
    public string ProviderId => "fake";

    public bool Fail { get; init; }

    public bool EmitToolRequest { get; init; }

    public List<RuntimeTestFakeSession> Sessions { get; } = [];

    public List<string> DeletedProviderSessionIds { get; } = [];

    public Task DeleteProviderSessionAsync(string providerSessionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DeletedProviderSessionIds.Add(providerSessionId);
        return Task.CompletedTask;
    }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        var session = new RuntimeTestFakeSession(Fail, EmitToolRequest);
        Sessions.Add(session);
        return Task.FromResult<IAgentSession>(session);
    }
}
