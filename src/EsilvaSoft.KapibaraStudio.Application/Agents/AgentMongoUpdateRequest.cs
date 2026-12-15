using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoUpdateRequest(string Database, string Collection, string IdEjson,
    string UpdateEjson, string ExpectedStateHash, int MaxTimeMs)
{
    public Guid SourceGenerationId { get; init; }
    public AgentMongoWriteApproval? Approval { get; init; }

    /// <summary>Complete approved pre-image (canonical EJSON from the snapshot), used as the atomic filter.</summary>
    public string? ExpectedStateEjson { get; init; }
}
