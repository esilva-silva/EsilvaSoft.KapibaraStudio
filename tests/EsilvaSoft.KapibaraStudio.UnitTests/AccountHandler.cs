using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AccountHandler(string providerId) : IAgentAccountHandler, IAgentCliAccountPresentationHandler
{
    public string ProviderId => providerId;
    public AgentAccountCheckPolicy CheckPolicy { get; } = new(true, false);
    public AgentCliProviderProfile Profile { get; } = new("Fixture CLI", "Fixture", "fixture login", "runtime-managed", "runtime-managed");
    public int Checks { get; private set; }
    public int SignIns { get; private set; }
    public int SignOuts { get; private set; }
    public AgentCliReadScope DescribeReadScope(string? candidateWorkspace) => AgentCliReadScope.None;
    public Task<AgentAccountStatus> CheckAsync(CancellationToken cancellationToken)
    {
        Checks++;
        return Task.FromResult(Status(AgentAccountAuthState.Subscription));
    }
    public Task<AgentAccountCommandResult> SignInAsync(CancellationToken cancellationToken)
    {
        SignIns++;
        return Task.FromResult(new AgentAccountCommandResult(AgentAccountCommandOutcome.Completed, Status(AgentAccountAuthState.Subscription)));
    }
    public Task<AgentAccountCommandResult> SignOutAsync(bool userConfirmedGlobalSignOut, CancellationToken cancellationToken)
    {
        Assert.That(userConfirmedGlobalSignOut, Is.True);
        SignOuts++;
        return Task.FromResult(new AgentAccountCommandResult(AgentAccountCommandOutcome.Completed, Status(AgentAccountAuthState.SignedOut)));
    }
    private static AgentAccountStatus Status(AgentAccountAuthState auth) => new(AgentAccountInstallState.Installed, null, auth);
}
