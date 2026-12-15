using Avalonia.Headless;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class Accounts(Task gate) : IAgentAccountManager
{
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public AgentAccountCheckPolicy DescribeCheckPolicy(string id) => new(true, false);
    public async Task<AgentAccountStatus> CheckAsync(string id, CancellationToken token)
    {
        Entered.TrySetResult();
        await gate.WaitAsync(token);
        return new(AgentAccountInstallState.Installed, null, AgentAccountAuthState.Subscription);
    }
    public Task<AgentAccountCommandResult> SignInAsync(string id, CancellationToken token) => throw new NotSupportedException();
    public Task<AgentAccountCommandResult> SignOutAsync(string id, bool confirmed, CancellationToken token) => throw new NotSupportedException();
}
