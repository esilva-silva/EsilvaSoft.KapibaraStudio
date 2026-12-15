namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>
/// Runtime attachment of one turn, with its redacted content. Never persisted: only <see cref="ToDescriptor"/> is.
/// <see cref="ToString"/> omits the content so it cannot leak into logs.
/// </summary>
public sealed record AgentContextAttachment(
    AgentAttachmentKind Kind,
    string DisplayName,
    string? PathOrName,
    string Content,
    long SizeBytes,
    string Sha256)
{
    public AgentAttachmentDescriptor ToDescriptor() => new(Kind, DisplayName, PathOrName, SizeBytes, Sha256);

    public override string ToString() =>
        $"{nameof(AgentContextAttachment)} {{ Kind = {Kind}, DisplayName = {DisplayName}, SizeBytes = {SizeBytes} }}";
}
