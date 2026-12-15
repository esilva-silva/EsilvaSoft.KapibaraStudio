using System.Collections.ObjectModel;

namespace EsilvaSoft.KapibaraStudio.Core.Agents;

public sealed record AgentQueryOrigin(Guid ConnectionId, Guid? SourceGenerationId, string? Database, string? Collection);
