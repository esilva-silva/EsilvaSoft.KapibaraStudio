namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Persistable description of an attachment that was sent: never its content. <see cref="PathOrName"/> is the path
/// relative to the workspace for workspace/active files inside it, otherwise only the file name (external files never
/// keep their absolute path). <see cref="Sha256"/> is the lowercase hex hash of the UTF-8 content actually sent (after
/// redaction), so the history can show identity without keeping data.
/// </summary>
public sealed record AgentAttachmentDescriptor(
    AgentAttachmentKind Kind,
    string DisplayName,
    string? PathOrName,
    long SizeBytes,
    string Sha256);
