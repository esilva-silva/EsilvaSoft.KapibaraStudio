using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentRuntimeInteractionTestInteractiveProvider : IAgentProvider
{
    public string ProviderId => "interactive";

    public bool SpoofApproval { get; init; }

    public AgentRuntimeInteractionTestInteractiveSession Session { get; } = new();

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        Session.SpoofApproval = SpoofApproval;
        return Task.FromResult<IAgentSession>(Session);
    }
}
