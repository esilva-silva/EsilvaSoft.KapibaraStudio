using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoDistinctQuery(string Database, string Collection, string Field,
    string FilterEjson, int MaximumValues, int MaxTimeMs);
