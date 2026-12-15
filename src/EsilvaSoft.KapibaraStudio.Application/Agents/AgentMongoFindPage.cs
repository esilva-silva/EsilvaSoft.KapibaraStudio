using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoFindPage(IReadOnlyList<string> DocumentsEjson, bool HasMore,
    bool Truncated, bool TargetVerified, bool ResultTooLarge);
