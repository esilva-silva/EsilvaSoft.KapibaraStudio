using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal readonly record struct AgentAttachmentResolverOutcome(AgentContextAttachment? Attachment, string DisplayName, AgentAttachmentError Error);
