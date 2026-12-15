using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentBenchReport(string Schema, int Warmup, int Iterations, string RequestedDevice, string CacheCondition,
    string ModelDefinitionSha256, string FixtureSha256, int ContextTokens, string Thinking, int? ThinkBudgetTokens,
    IReadOnlyList<int> Seeds, int MemoryIntervalMs, AgentBenchSummary Summary, IReadOnlyList<AgentBenchSample> Samples,
    string IdeCommit, string GenAiVersion);
