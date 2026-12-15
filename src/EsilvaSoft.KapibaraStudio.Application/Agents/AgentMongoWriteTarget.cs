using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Document target uses <see cref="IdEjson"/>; index target uses <see cref="IndexName"/>.</summary>
public sealed record AgentMongoWriteTarget(AgentMongoWriteTargetKind Kind, string Database, string Collection,
    string? IdEjson, string? IndexName, int MaxTimeMs)
{
    /// <summary>Generation the preview is bound to; a profile with another generation reads nothing.</summary>
    public Guid SourceGenerationId { get; init; }
}
