using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

/// <summary>A connection the Permissions window can offer for "Conexões acessíveis" (logical ID and display name only).</summary>
public sealed record AgentConnectionChoice(Guid Id, string Name);
