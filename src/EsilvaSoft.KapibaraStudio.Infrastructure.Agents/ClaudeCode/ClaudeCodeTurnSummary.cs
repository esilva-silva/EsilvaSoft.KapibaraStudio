using System.Runtime.CompilerServices;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>
/// Estado final de um turno do Claude Code visto pelo adapter. <see cref="AgentTurnOutcome.OutcomeUnknown"/> quando a
/// árvore de processos foi encerrada (cancelamento): o que a CLI já fez não é desfeito nem confirmado.
/// </summary>
internal sealed record ClaudeCodeTurnSummary(
    AgentTurnOutcome Outcome,
    string? ErrorCode,
    bool Resumed,
    double? TotalCostUsd = null,
    long? InputTokens = null,
    long? OutputTokens = null,
    int? NumTurns = null,
    int PermissionDenials = 0,
    string? TerminalReason = null,
    int ApiRetries = 0,
    string? LastApiRetryCategory = null,
    int NativeToolCalls = 0,
    int DiscardedLines = 0,
    string? ObservedModel = null)
{
    /// <summary>Chamadas de tools do produto (MCP) observadas; o broker as executou e auditou.</summary>
    public int ProductToolCalls { get; init; }

    /// <summary>Estado do canal MCP da sessão neste turno (nulo quando o plano não usou o canal).</summary>
    public AgentMcpChannelStatus? McpStatus { get; init; }

    /// <summary>A sessão persistida não existia mais e o turno continuou numa sessão nova (aviso visível publicado).</summary>
    public bool ResumeFallback { get; init; }
}
