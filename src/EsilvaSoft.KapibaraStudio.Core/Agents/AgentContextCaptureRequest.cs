namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// What the originating tab asks to share. Captured synchronously by the caller from its own tab state, never from the
/// explorer selection, before any await.
/// </summary>
public sealed record AgentContextCaptureRequest(
    string TabId,
    long DocumentVersion,
    string? ConnectionId = null,
    string? DatabaseName = null,
    string? CollectionName = null,
    string? EditorText = null,
    string? SelectedText = null);
