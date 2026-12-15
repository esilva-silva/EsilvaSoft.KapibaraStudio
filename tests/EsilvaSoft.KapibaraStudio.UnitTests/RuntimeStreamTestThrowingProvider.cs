using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestThrowingProvider : IAgentProvider
{
    public string ProviderId => "throwing";

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("SECRET_TOKEN");
}
