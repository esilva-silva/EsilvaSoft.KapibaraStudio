using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentModelRunTaskResult(string Id, string Outcome, string? RuntimeErrorCode, AgentModelToolCall[] ToolCalls, string Answer,
    int AnswerChars, int? ReasoningTokens, bool? ReasoningTruncated, int Proposals, double DurationMs,
    bool ExpectedToolsCalled, bool ExpectedToolsSucceeded, bool ForbiddenToolsAvoided, bool AnswerContainsExpected, bool AllToolCallsSucceeded,
    bool Passed,
    string[] MissingTools, string[] MissingAnswerParts, FixtureMongoCommand[] MongoCommands)
{
    /// <summary>Semente de amostragem desta execução; nula quando a rodada não fixou sementes.</summary>
    public int? Seed { get; init; }
    /// <summary>Tempo até o primeiro pedaço de resposta visível (depois do raciocínio); nulo se não houve resposta.</summary>
    public double? FirstAnswerMs { get; init; }
    /// <summary>Blocos de raciocínio concluídos no turno e quantos deles foram cortados pelo orçamento.</summary>
    public int ReasoningBlocks { get; init; }
    public int ReasoningBlocksTruncated { get; init; }
}
