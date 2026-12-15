using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// A chip to resolve. <see cref="Path"/> is used only by workspace (relative or absolute) and external files.
/// <see cref="ToString"/> shows the file name only.
/// </summary>
public sealed record AgentAttachmentRequest(AgentAttachmentKind Kind, string? Path = null)
{
    public override string ToString() =>
        $"{nameof(AgentAttachmentRequest)} {{ Kind = {Kind}, Name = {AgentAttachmentResolver.SafeFileName(Path)} }}";
}
