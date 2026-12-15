using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// Before-state for approval. <see cref="StateHash"/> is lowercase hex SHA-256 of the canonical Extended JSON of the
/// document (or of the index definition), computed by the source; <see cref="Exists"/> false means no target.
/// <see cref="StateEjson"/> is canonical EJSON and is exactly what update/delete send back as the pre-image filter.
/// </summary>
public sealed record AgentMongoWriteSnapshot(bool Exists, string? StateEjson, string? StateHash,
    bool TargetVerified, bool ResultTooLarge);
