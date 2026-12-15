using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class PromptHost(string folder, string? activeFileName) : IAgentChatHost
{
    public string? WorkspaceFolder => folder;

    public AgentWorkspaceContext CaptureWorkspace() => new(DateTimeOffset.UtcNow,
        WorkspaceFolder: folder, ActiveFileName: activeFileName, TabId: "tab-a", DocumentVersion: 1);

    public IReadOnlyList<AgentConnectionChoice> ListConnections() => [];

    public Task<IAgentBufferEditor?> OpenEditorAsync(string? targetPath, string? tabId) =>
        Task.FromResult<IAgentBufferEditor?>(null);

    public void OnPanelPreferencesChanged() { }
}
