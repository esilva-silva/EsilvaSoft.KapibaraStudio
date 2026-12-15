using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestFakeBindings : IAgentToolBindingProvider
{
    public AgentPrincipal Principal { get; } = new(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 1);

    public ConcurrentQueue<AgentToolBinding?> Next { get; } = new();

    public Task<AgentToolBinding?> ResolveAsync(AgentSessionId sessionId, AgentTurnId turnId, string providerId,
        string toolName, CancellationToken cancellationToken) =>
        Task.FromResult(Next.TryDequeue(out var configured)
            ? configured
            : Default?.Invoke(providerId) ??
              new AgentToolBinding(Principal, AgentOutputDestination.ProviderExternal(providerId), AgentOutputDataScope.Metadata));

    public Func<string, AgentToolBinding?>? Default { get; set; }
}
