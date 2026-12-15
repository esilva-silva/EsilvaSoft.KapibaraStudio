using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Opaque reference to one open session channel. Knowing it grants nothing; the provisioner validates it.</summary>
public sealed record AgentMcpChannelHandle(Guid ChannelId, string ProviderId, Guid ConversationId);
