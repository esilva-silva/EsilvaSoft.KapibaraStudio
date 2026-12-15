using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentMongoExplainResult(string PlanEjson, bool TargetVerified, bool ResultTooLarge);
