using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

// Keep user/model content out of the report's types, including task IDs, generated tool names and raw errors.
internal sealed record AgentBenchSample(int Iteration, string TaskSha256, string AnswerSha256, int? Seed, bool Passed,
    string Outcome, string? Provider, string? Backend, double DurationMs, double? FirstAnswerMs,
    long? ReasoningTokens, bool ReasoningBudgetExceeded, LocalToolCallRejection? ToolCallRejection,
    long? GeneratedTokens, long? CacheReusedTokens, double? TokensPerSecond);
