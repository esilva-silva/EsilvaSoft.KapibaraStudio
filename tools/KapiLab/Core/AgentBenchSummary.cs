using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentBenchSummary(int Turns, int Passed, int AnsweredTurns, double? FirstAnswerMsMean, double? FirstAnswerMsP95,
    long? ReasoningTokens, int ReasoningBudgetExceededTurns, int InvalidEnvelopeTurns, int OutsidePlanTurns,
    int ToolCallLimitTurns, double? TokensPerSecondMean, long PeakWorkingSetBytes);
