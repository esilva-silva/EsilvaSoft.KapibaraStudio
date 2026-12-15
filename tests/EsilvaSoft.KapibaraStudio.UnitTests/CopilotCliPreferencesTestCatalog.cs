using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class CopilotCliPreferencesTestCatalog : IAgentProviderCatalog
{
    public IReadOnlyList<AgentProviderPresentation> List() =>
    [new(AgentProviderIds.GitHubCopilotSubscription, "Copilot", AgentDataDestinationKind.External, true,
        ["auto"], [AgentAuthenticationMethod.OfficialCliDelegated], AgentProviderAuthState.Configured)];
}
