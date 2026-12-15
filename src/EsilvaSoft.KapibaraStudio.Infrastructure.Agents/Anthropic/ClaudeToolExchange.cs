using System.Text.Json;
using System.Threading.Channels;
using Anthropic.Models.Messages;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>Registra chamadas pendentes no turno e reúne os resultados do runtime na ordem de origem.</summary>
internal sealed class ClaudeToolExchange(ClaudeAgentBudget budget)
{
    internal async Task<(List<ContentBlockParam> Results, int Chars, string? Error)> ExchangeToolCallsAsync(
        ClaudeTurnContext turn, IReadOnlyList<ClaudeToolCallState> calls, ClaudeTurnUsage usage, ChannelWriter<AgentProviderEvent> writer)
    {
        var waits = new List<(ClaudeToolCallState Call, ClaudePendingToolCall? Pending)>(calls.Count);
        foreach (var call in calls)
        {
            if (++usage.ToolCalls > budget.MaxToolCallsPerTurn)
            {
                return ([], 0, ClaudeErrorCodes.ToolCallBudgetExceeded);
            }

            if (call.LocalError is not null)
            {
                // Argumentos incompletos, inválidos ou grandes demais: nunca chegam ao runtime como pedido de tool.
                waits.Add((call, null));
                continue;
            }

            var id = AgentToolCallId.New();
            var pending = new ClaudePendingToolCall(call.NativeId);
            // Registra antes de publicar: um resultado imediato do runtime sempre encontra a chamada.
            turn.Pending[id] = pending;
            waits.Add((call, pending));
            await writer.WriteAsync(new AgentProviderEvent(AgentEventKind.ToolRequested, ToolCallId: id,
                ToolName: call.Name, ArgumentsJson: call.ArgumentsJson), turn.UserToken).ConfigureAwait(false);
        }

        var tasks = waits.Where(static item => item.Pending is not null).Select(static item => (Task)item.Pending!.Result.Task).ToArray();
        try
        {
            await Task.WhenAll(tasks).WaitAsync(budget.ToolResultTimeout, turn.WorkToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return ([], 0, ClaudeErrorCodes.ToolResultTimeout);
        }
        catch (OperationCanceledException) when (!turn.UserToken.IsCancellationRequested && turn.WorkToken.IsCancellationRequested)
        {
            return ([], 0, ClaudeErrorCodes.TurnTimeout);
        }

        var results = new List<ContentBlockParam>(waits.Count);
        var chars = 0;
        foreach (var (call, pending) in waits)
        {
            var (text, isError) = pending is null
                ? (ErrorPayload("Failed", call.LocalError!), true)
                : ToToolResultContent(await pending.Result.Task.ConfigureAwait(false));
            chars += text.Length;
            results.Add(new ToolResultBlockParam { ToolUseID = call.NativeId, Content = text, IsError = isError });
        }

        return (results, chars, null);
    }

    /// <summary>Resultado do registry devolvido como dado. Falhas carregam só status e código seguro.</summary>
    private (string Text, bool IsError) ToToolResultContent(AgentToolResult result)
    {
        if (result.Status == AgentToolResultStatus.Succeeded)
        {
            var data = string.IsNullOrEmpty(result.Data) ? "{}" : result.Data;
            return data.Length > budget.MaxToolResultChars
                ? (ErrorPayload("Failed", "ToolResultTooLarge"), true)
                : (data, false);
        }

        return (ErrorPayload(result.Status.ToString(), SafeCode(result.ErrorCode) ?? result.Status.ToString()), true);
    }

    private static string ErrorPayload(string status, string code) =>
        JsonSerializer.Serialize(new ToolErrorPayload(status, code), ClaudeJsonContext.Default.ToolErrorPayload);

    private static string? SafeCode(string? code) =>
        code is { Length: > 0 and <= 64 } && code.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.' or '-')
            ? code
            : null;
}
