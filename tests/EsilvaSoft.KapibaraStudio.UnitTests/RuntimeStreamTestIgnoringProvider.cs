using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestIgnoringProvider : IAgentProvider
{
    public string ProviderId => "ignoring";

    public RuntimeStreamTestIgnoringSession Session { get; } = new();

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(Session);
}
