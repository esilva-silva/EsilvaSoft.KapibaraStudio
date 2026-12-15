using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record AgentReasoningPreference(bool Enabled, int BudgetTokens = 512, bool Persist = false, int RetentionDays = 7);
