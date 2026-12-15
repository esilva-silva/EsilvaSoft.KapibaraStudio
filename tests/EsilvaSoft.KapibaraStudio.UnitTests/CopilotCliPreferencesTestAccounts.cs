using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CopilotCliPreferencesTestAccounts(Configuration configuration) : IAgentAccountManager
{
    public TaskCompletionSource<string?> CheckedPath { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public AgentAccountCheckPolicy DescribeCheckPolicy(string providerId) => new(true, true);
    public Task<AgentAccountStatus> CheckAsync(string providerId, CancellationToken cancellationToken)
    {
        CheckedPath.TrySetResult(configuration.ExecutablePath);
        return Task.FromResult(new AgentAccountStatus(AgentAccountInstallState.Installed, "synthetic", AgentAccountAuthState.Subscription));
    }
    public Task<AgentAccountCommandResult> SignInAsync(string providerId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<AgentAccountCommandResult> SignOutAsync(string providerId, bool userConfirmedGlobalSignOut, CancellationToken cancellationToken) => throw new NotSupportedException();
}
