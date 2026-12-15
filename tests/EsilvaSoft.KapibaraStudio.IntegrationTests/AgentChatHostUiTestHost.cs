using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AgentChatHostUiTestHost : IAsyncDisposable
{
    public required WorkspaceTestContext Context { get; init; }
    public required WorkspaceViewModel Model { get; init; }
    public required MainWindow Window { get; init; }
    public ChannelAgentRuntime? Runtime { get; init; }

    public async ValueTask DisposeAsync()
    {
        if (Model.ActiveAgentChat is { ActiveTurnId: { } turn } && Runtime is not null)
        {
            Runtime.Push(turn, AgentEventKind.TaskCompleted, outcome: AgentTurnOutcome.Cancelled);
            await AgentChatHostUiTests.PumpAsync(() => Model.ActiveAgentChat?.ActiveTurnId is null);
        }

        // The window's normal close flow saves the session and disposes the workspace (and every tab chat).
        Window.Close();
        await AgentChatHostUiTests.PumpAsync(() => !Window.IsVisible);
        Model.Dispose();
        Context.Dispose();
    }
}
