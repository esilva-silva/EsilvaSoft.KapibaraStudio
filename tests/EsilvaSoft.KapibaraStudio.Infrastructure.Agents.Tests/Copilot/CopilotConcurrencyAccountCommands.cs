using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Copilot;

internal sealed class CopilotConcurrencyAccountCommands : ICopilotAccountCommands
{
    public TaskCompletionSource<CopilotAccountCommandState> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Actions;
    public bool FailLaunch;
    public bool IsCliInstalled() => true;
    public Task<CopilotAccountCommandState> RunVisibleAsync(string action, CancellationToken token)
    {
        Actions++;
        if (FailLaunch) throw new IOException("synthetic launcher failure");
        return Completion.Task.WaitAsync(token);
    }
}
