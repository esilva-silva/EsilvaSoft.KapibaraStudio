using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoIndexPage(IReadOnlyList<AgentMongoIndexSummary> Indexes,
    bool Truncated, bool TargetVerified);
