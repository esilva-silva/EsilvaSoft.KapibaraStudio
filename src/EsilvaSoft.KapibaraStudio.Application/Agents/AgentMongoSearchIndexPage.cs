using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoSearchIndexPage(IReadOnlyList<AgentMongoSearchIndexSummary> Indexes,
    bool Truncated, bool TargetVerified);
