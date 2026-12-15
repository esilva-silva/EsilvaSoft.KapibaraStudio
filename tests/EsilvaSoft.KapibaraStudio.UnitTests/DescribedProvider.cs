using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class DescribedProvider(
    string providerId,
    bool isLocal,
    Func<AgentProviderDescriptor>? describe = null,
    Func<CancellationToken, Task<AgentProviderStatus>>? status = null) : IAgentProvider
{
    public int StatusCalls { get; private set; }

    public string ProviderId { get; } = providerId;

    public bool IsLocal { get; } = isLocal;

    public AgentProviderDescriptor Describe() => describe?.Invoke() ?? AgentProviderDescriptor.Minimal(ProviderId);

    public Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        StatusCalls++;
        return status?.Invoke(cancellationToken) ?? Task.FromResult(AgentProviderStatus.NotReported);
    }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
