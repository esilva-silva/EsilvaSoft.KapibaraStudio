using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary><see cref="DocumentEjson"/> always contains the <c>_id</c> fixed before approval.</summary>
public sealed record AgentMongoInsertRequest(string Database, string Collection, string DocumentEjson,
    int MaxTimeMs)
{
    public Guid SourceGenerationId { get; init; }
    public AgentMongoWriteApproval? Approval { get; init; }
}
