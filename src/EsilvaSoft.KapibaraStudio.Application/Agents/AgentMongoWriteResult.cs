using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary><see cref="ResultEjson"/> carries only canonical ids/names (inserted id, created index name).</summary>
public sealed record AgentMongoWriteResult(AgentMongoWriteStatus Status, long AffectedCount, string? ResultEjson,
    bool TargetVerified);
