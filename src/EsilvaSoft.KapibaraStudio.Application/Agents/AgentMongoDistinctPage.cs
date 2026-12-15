using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoDistinctPage(IReadOnlyList<string> ValuesEjson, bool Truncated,
    bool TargetVerified, bool ResultTooLarge, AgentMongoDistinctTruncationReason? TruncationReason = null);
