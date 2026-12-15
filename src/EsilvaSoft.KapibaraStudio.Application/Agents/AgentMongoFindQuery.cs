using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoFindQuery(string Database, string Collection, string FilterEjson,
    string? ProjectionEjson, string? SortEjson, int Limit, int Skip, int MaxTimeMs);
