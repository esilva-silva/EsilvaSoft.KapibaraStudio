using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoDropIndexRequest(string Database, string Collection, string IndexName,
    string ExpectedStateHash, int MaxTimeMs)
{
    public Guid SourceGenerationId { get; init; }
    public AgentMongoWriteApproval? Approval { get; init; }
}
