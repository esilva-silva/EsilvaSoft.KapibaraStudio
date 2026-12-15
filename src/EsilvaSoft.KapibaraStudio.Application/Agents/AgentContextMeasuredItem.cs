using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentContextMeasuredItem(AgentAttachmentKind Kind, long Bytes);
