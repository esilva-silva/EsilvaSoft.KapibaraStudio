using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>One refused request; <see cref="DisplayName"/> is a file name or chip label, never an absolute path.</summary>
public sealed record AgentAttachmentFailure(
    int RequestIndex, AgentAttachmentKind Kind, string DisplayName, AgentAttachmentError Error);
