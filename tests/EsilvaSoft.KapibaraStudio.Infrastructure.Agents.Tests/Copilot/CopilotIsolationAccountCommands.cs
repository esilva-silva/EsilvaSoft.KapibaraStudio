using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotIsolationAccountCommands : ICopilotAccountCommands
{
    public bool Installed = true;
    public CopilotCliAvailability? Diagnostic;
    public int Probes;
    public CopilotAccountCommandState Result = CopilotAccountCommandState.Completed;
    public readonly List<string> Actions = [];
    public bool IsCliInstalled() { Probes++; return Installed; }
    public CopilotCliAvailability ProbeCli()
    {
        Probes++;
        return Diagnostic ?? (Installed ? CopilotCliAvailability.Available : CopilotCliAvailability.NotFound);
    }
    public Task<CopilotAccountCommandState> RunVisibleAsync(string action, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested(); Actions.Add(action); return Task.FromResult(Result);
    }
}
