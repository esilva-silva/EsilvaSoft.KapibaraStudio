using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotLifecycleAccountCommands : ICopilotAccountCommands
{
    public int Actions;
    public bool IsCliInstalled() => true;
    public Task<CopilotAccountCommandState> RunVisibleAsync(string action, CancellationToken cancellationToken)
    { Actions++; return Task.FromResult(CopilotAccountCommandState.Completed); }
}
