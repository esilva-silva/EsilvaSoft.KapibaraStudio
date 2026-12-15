using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class FakeAgentCatalog(params AgentProviderPresentation[] providers) : IAgentProviderCatalog
{
    public List<AgentProviderPresentation> Providers { get; } = [.. providers];

    public int Calls { get; private set; }

    public IReadOnlyList<AgentProviderPresentation> List()
    {
        Calls++;
        return [.. Providers];
    }

    public static AgentProviderPresentation External(string id, string name, AgentProviderAuthState auth = AgentProviderAuthState.Configured) =>
        new(id, name, AgentDataDestinationKind.External, true, ["model-a", "model-b"], [AgentAuthenticationMethod.ApiKey], auth,
            SupportsToolCalling: true);

    public static AgentProviderPresentation Local(string id, string name) =>
        new(id, name, AgentDataDestinationKind.Local, true, [], [AgentAuthenticationMethod.None], AgentProviderAuthState.NotRequired);
}
