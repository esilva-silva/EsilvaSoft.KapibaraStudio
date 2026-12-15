using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoFindByIdQuery(string Database, string Collection, string IdEjson,
    int MaxTimeMs);
