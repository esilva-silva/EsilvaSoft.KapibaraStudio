using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Mutable active-tab state exposed to the global chat through the workspace host contract.</summary>
internal sealed class AgentChatTabFixture : IAgentChatHost
{
    public string TabId { get; init; } = "tab-a";
    public long Version { get; set; } = 1;
    public string? ConnectionId { get; set; } = "conn-1";
    public string? ConnectionLabel { get; set; } = "Produção";
    public string? Database { get; set; } = "shop";
    public string? Collection { get; set; } = "orders";
    public string? Selection { get; set; }
    public string? ActiveFilePath { get; set; }
    public string? WorkspaceFolder { get; set; }
    public int Captures { get; private set; }

    // Keep the existing test call sites readable while the chat takes a workspace host.
    public IAgentChatHost Capture => this;

    public AgentWorkspaceContext CaptureWorkspace()
    {
        Captures++;
        return new(DateTimeOffset.UtcNow, WorkspaceFolder: WorkspaceFolder, ActiveFilePath: ActiveFilePath,
            ActiveFileName: ActiveFilePath is null ? null : Path.GetFileName(ActiveFilePath), TabId: TabId, DocumentVersion: Version,
            BufferText: Selection, ConnectionId: ConnectionId, ConnectionName: ConnectionLabel,
            DatabaseName: Database, CollectionName: Collection);
    }

    public IReadOnlyList<AgentConnectionChoice> ListConnections() => [];

    public Task<IAgentBufferEditor?> OpenEditorAsync(string? targetPath, string? tabId) => Task.FromResult<IAgentBufferEditor?>(null);

    public void OnPanelPreferencesChanged() { }
}
