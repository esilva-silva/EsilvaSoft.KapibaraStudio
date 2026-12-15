using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal readonly record struct MongoAgentWriteOutcome(AgentMongoWriteStatus Status, long Affected, string? ResultEjson);
