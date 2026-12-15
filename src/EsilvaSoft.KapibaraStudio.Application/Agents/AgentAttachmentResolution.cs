using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Resolved attachments (in request order) and the refusals. Callers should not send when any refusal exists.</summary>
public sealed record AgentAttachmentResolution(
    IReadOnlyList<AgentContextAttachment> Attachments, IReadOnlyList<AgentAttachmentFailure> Failures)
{
    public bool Succeeded => Failures.Count == 0;

    public long TotalBytes => Attachments.Sum(static attachment => attachment.SizeBytes);
}
