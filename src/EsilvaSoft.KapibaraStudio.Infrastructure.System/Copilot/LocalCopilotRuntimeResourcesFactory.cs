using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;


internal sealed class LocalCopilotRuntimeResourcesFactory : ICopilotRuntimeResourcesFactory
{
    private readonly ICopilotCliConfiguration _configuration;
    public LocalCopilotRuntimeResourcesFactory(ICopilotCliConfiguration configuration) => _configuration = configuration;
    public ICopilotRuntimeResources Create() => new LocalCopilotRuntimeResources(configuration: _configuration);
}
