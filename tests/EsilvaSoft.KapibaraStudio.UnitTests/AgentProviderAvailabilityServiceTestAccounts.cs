using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AgentProviderAvailabilityServiceTestAccounts(AgentAccountCheckPolicy policy) : IAgentAccountManager
{
    public int CheckCalls { get; private set; }
    public List<string> CheckedProviders { get; } = [];
    public Func<string, CancellationToken, Task<AgentAccountStatus>> Check { get; set; } =
        (_, _) => Task.FromResult(new AgentAccountStatus(AgentAccountInstallState.Installed, "1.0", AgentAccountAuthState.Subscription));

    public AgentAccountCheckPolicy DescribeCheckPolicy(string providerId) =>
        providerId == AgentProviderAvailabilityServiceTests.ProviderId ? policy : AgentAccountCheckPolicy.Unsupported;

    public Task<AgentAccountStatus> CheckAsync(string providerId, CancellationToken cancellationToken)
    {
        CheckCalls++;
        CheckedProviders.Add(providerId);
        return Check(providerId, cancellationToken);
    }

    public Task<AgentAccountCommandResult> SignInAsync(string providerId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<AgentAccountCommandResult> SignOutAsync(string providerId, bool userConfirmedGlobalSignOut,
        CancellationToken cancellationToken) => throw new NotSupportedException();
}
