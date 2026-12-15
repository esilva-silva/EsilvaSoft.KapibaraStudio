using System.Runtime.CompilerServices;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StartupAccountManager(string providerId, Task gate) : IAgentAccountManager
{
    public TaskCompletionSource CheckEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public AgentAccountCheckPolicy DescribeCheckPolicy(string candidate) => candidate == providerId
        ? new AgentAccountCheckPolicy(true, false)
        : AgentAccountCheckPolicy.Unsupported;
    public async Task<AgentAccountStatus> CheckAsync(string candidate, CancellationToken token)
    {
        CheckEntered.SetResult();
        await gate.WaitAsync(token);
        return new AgentAccountStatus(AgentAccountInstallState.Installed, null, AgentAccountAuthState.Subscription);
    }
    public Task<AgentAccountCommandResult> SignInAsync(string candidate, CancellationToken token) => throw new NotSupportedException();
    public Task<AgentAccountCommandResult> SignOutAsync(string candidate, bool confirmed, CancellationToken token) => throw new NotSupportedException();
}
