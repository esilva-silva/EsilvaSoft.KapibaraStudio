using System.Globalization;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>Resumo do <c>result</c> (somente números e tokens seguros; nunca texto da resposta ou dos erros).</summary>
internal sealed record ClaudeCodeResultInfo(
    bool IsError,
    string? Subtype,
    int? NumTurns,
    double? TotalCostUsd,
    long? InputTokens,
    long? OutputTokens,
    int PermissionDenials,
    string? TerminalReason,
    int? ApiErrorStatus,
    bool SessionNotFound)
{
    public long? CacheReadTokens { get; init; }
    public long? CacheWriteTokens { get; init; }
}
