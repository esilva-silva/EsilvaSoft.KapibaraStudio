using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoCountQuery(string Database, string Collection, string FilterEjson, int MaxTimeMs);
