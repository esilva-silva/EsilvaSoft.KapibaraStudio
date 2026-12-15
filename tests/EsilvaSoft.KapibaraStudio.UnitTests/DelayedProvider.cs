using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class DelayedProvider(string id) : IAgentProvider
{
    private readonly TaskCompletionSource<AgentProviderStatus> _first = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _calls;

    public TaskCompletionSource FirstCallStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public string ProviderId => id;
    public AgentProviderDescriptor Describe() => new(id, id, [AgentAuthenticationMethod.OfficialCliDelegated],
        new AgentProviderCapabilities { Chat = true, Streaming = true, UsesNetwork = true });

    public Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken) =>
        Interlocked.Increment(ref _calls) == 1 ? StartFirstCall() : Task.FromResult(
            new AgentProviderStatus(true, AgentProviderAuthState.Configured,
                new AgentProviderCapabilities { Chat = true, Streaming = true, UsesNetwork = true }, ["m"], "m"));

    public void CompleteFirstCall(AgentProviderStatus status) => _first.TrySetResult(status);

    private Task<AgentProviderStatus> StartFirstCall()
    {
        FirstCallStarted.TrySetResult();
        return _first.Task;
    }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Nenhuma sessão nestes testes.");
}
