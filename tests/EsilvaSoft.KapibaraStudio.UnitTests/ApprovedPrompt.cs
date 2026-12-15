using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ApprovedPrompt : IAgentToolConfirmationPrompt, IDisposable
{
    private CancellationTokenRegistration _registration;
    public TaskCompletionSource Expired { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Calls { get; private set; }
    public Exception? Failure { get; set; }
    public Task<AgentToolConfirmationDecision> ConfirmAsync(AgentToolConfirmationRequest request, CancellationToken token)
    {
        Calls++;
        if (Failure is { } failure) return Task.FromException<AgentToolConfirmationDecision>(failure);
        _registration = token.Register(() => Expired.TrySetResult());
        return Task.FromResult(AgentToolConfirmationDecision.ApprovedOnce);
    }
    public void Dispose() => _registration.Dispose();
}
