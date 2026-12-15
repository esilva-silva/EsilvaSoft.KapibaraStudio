using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoCreateIndexRequest(string Database, string Collection, string KeysEjson,
    string? Name, bool Unique, bool Sparse, int MaxTimeMs)
{
    public Guid SourceGenerationId { get; init; }
    public AgentMongoWriteApproval? Approval { get; init; }
}
