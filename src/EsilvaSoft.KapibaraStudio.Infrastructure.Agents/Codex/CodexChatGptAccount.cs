using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;


/// <summary>Allowlisted account data safe for local presentation; no identity or credential is retained.</summary>
internal sealed record CodexChatGptAccount(string? PlanType);
