using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RealTabHost(WorkspaceTabViewModel tab) : IAgentChatHost
{
    public AgentWorkspaceContext CaptureWorkspace() => tab.CaptureAgentChatSnapshot();
    public string? WorkspaceFolder => null;
    public IReadOnlyList<AgentConnectionChoice> ListConnections() => [];
    public Task<IAgentBufferEditor?> OpenEditorAsync(string? targetPath, string? tabId) =>
        Task.FromResult<IAgentBufferEditor?>(null);
    public void OnPanelPreferencesChanged() { }
}
