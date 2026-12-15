using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;


public sealed record CodexSubscriptionStatus(CodexSubscriptionState State, string? PlanType = null);
