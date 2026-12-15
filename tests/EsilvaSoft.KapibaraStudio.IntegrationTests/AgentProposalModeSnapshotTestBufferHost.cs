using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AgentProposalModeSnapshotTestBufferHost : IAgentChatHost
{
    public const string OriginTab = "origin-tab";
    public const string Original = "const value = 1;\n";
    public const string Proposed = "const value = 2;\n";
    public string ActiveTab { get; set; } = OriginTab;
    public string? WorkspaceFolder => null;
    public AgentProposalModeSnapshotTestBuffer Editor { get; } = new();
    public int OpenCalls { get; private set; }
    public string? LastOpenedTab { get; private set; }
    public string? LastOpenedPath { get; private set; }
    public AgentWorkspaceContext CaptureWorkspace() => new(DateTimeOffset.UtcNow, TabId: ActiveTab,
        DocumentVersion: 1, ActiveFileName: "Consulta sintética", BufferText: Editor.Text);
    public IReadOnlyList<AgentConnectionChoice> ListConnections() => [];
    public Task<IAgentBufferEditor?> OpenEditorAsync(string? targetPath, string? tabId)
    {
        OpenCalls++;
        LastOpenedTab = tabId;
        LastOpenedPath = targetPath;
        return Task.FromResult<IAgentBufferEditor?>(tabId == OriginTab && targetPath is null ? Editor : null);
    }
    public void OnPanelPreferencesChanged() { }
}
