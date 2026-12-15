using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using GitHub.Copilot;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;

internal sealed class InjectedAccountCommands(Func<bool> installed) : ICopilotAccountCommands
{
    private readonly Func<bool> _installed = installed ?? throw new ArgumentNullException(nameof(installed));
    public bool IsCliInstalled() => _installed();
    public Task<CopilotAccountCommandState> RunVisibleAsync(string action, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Inject account commands explicitly for an injected runtime.");
}
