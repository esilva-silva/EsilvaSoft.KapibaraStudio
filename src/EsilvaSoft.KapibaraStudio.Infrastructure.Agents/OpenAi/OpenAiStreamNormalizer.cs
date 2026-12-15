using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using OpenAI.Chat;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

/// <summary>Converte o stream da rodada em eventos. Só propõe ferramentas anunciadas quando a resposta está completa.</summary>
internal sealed class OpenAiStreamNormalizer(OpenAiAgentProviderOptions settings)
{
    internal async Task<OpenAiRoundOutcome> StreamRoundAsync(
        OpenAiActiveTurn turn, Func<CancellationToken, IAsyncEnumerator<StreamingChatCompletionUpdate>> openStream,
        OpenAiToolCatalog tools, OpenAiTurnBudget budget, CancellationToken token)
    {
        using var round = CancellationTokenSource.CreateLinkedTokenSource(token);
        round.CancelAfter(settings.RoundTimeout);
        var text = new StringBuilder();
        var calls = new SortedDictionary<int, OpenAiCallBuilder>();
        ChatFinishReason? finish = null;
        long? tokens = null;
        AgentMessageId? messageId = null;
        var received = 0;
        var usageObservationId = Guid.NewGuid().ToString("N");
        long usageRevision = 0;
        string? failure = null;

        IAsyncEnumerator<StreamingChatCompletionUpdate>? stream = null;
        try
        {
            stream = openStream(round.Token);
            while (failure is null)
            {
                bool hasNext;
                try
                {
                    hasNext = await stream.MoveNextAsync().ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (OperationCanceledException)
                {
                    // Round deadline or the SDK network timeout; never retried, the turn ends.
                    failure = OpenAiFailureCodes.ProviderTimeout;
                    break;
                }
                catch (Exception exception)
                {
                    failure = OpenAiFailureCodes.FromException(exception);
                    break;
                }

                if (!hasNext)
                {
                    break;
                }

                var update = stream.Current;
                foreach (var part in update.ContentUpdate)
                {
                    if (string.IsNullOrEmpty(part.Text))
                    {
                        continue;
                    }

                    if (!budget.TryReceive(part.Text.Length, settings.MaxResponseCharsPerTurn))
                    {
                        failure = OpenAiFailureCodes.ResponseBudgetExceeded;
                        break;
                    }

                    received += part.Text.Length;
                    text.Append(part.Text);
                    messageId ??= await StartMessageAsync(turn).ConfigureAwait(false);
                    await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.MessageDelta, part.Text, MessageId: messageId))
                        .ConfigureAwait(false);
                }

                if (failure is null && !string.IsNullOrEmpty(update.RefusalUpdate))
                {
                    // A refusal is model text shown to the user as part of the message.
                    if (!budget.TryReceive(update.RefusalUpdate.Length, settings.MaxResponseCharsPerTurn))
                    {
                        failure = OpenAiFailureCodes.ResponseBudgetExceeded;
                        break;
                    }

                    received += update.RefusalUpdate.Length;
                    text.Append(update.RefusalUpdate);
                    messageId ??= await StartMessageAsync(turn).ConfigureAwait(false);
                    await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.MessageDelta, update.RefusalUpdate,
                        MessageId: messageId)).ConfigureAwait(false);
                }

                foreach (var callUpdate in update.ToolCallUpdates)
                {
                    if (failure is not null)
                    {
                        break;
                    }

                    if (!calls.TryGetValue(callUpdate.Index, out var builder))
                    {
                        if (calls.Count >= settings.MaxToolCallsPerRound)
                        {
                            failure = OpenAiFailureCodes.ToolCallLimitExceeded;
                            break;
                        }

                        builder = new OpenAiCallBuilder();
                        calls.Add(callUpdate.Index, builder);
                    }

                    if (callUpdate.ToolCallId is not null) builder.NativeId = callUpdate.ToolCallId;
                    if (callUpdate.FunctionName is not null) builder.Name = callUpdate.FunctionName;
                    if (callUpdate.FunctionArgumentsUpdate is { } fragment)
                    {
                        var piece = fragment.ToString();
                        if (builder.Arguments.Length + piece.Length > settings.MaxToolArgumentsChars ||
                            !budget.TryReceive(piece.Length, settings.MaxResponseCharsPerTurn))
                        {
                            failure = OpenAiFailureCodes.ResponseBudgetExceeded;
                            break;
                        }

                        received += piece.Length;
                        builder.Arguments.Append(piece);
                    }
                }

                if (update.FinishReason is { } reason)
                {
                    finish = reason;
                }

                if (update.Usage is { } usage)
                {
                    tokens = usage.TotalTokenCount;
                    await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.UsageUpdated)
                    {
                        Usage = new AgentUsageMetrics(usageObservationId, AgentUsageScope.CallTotal, usageRevision++,
                            "openai.chat.completion.usage", usage.InputTokenCount, usage.OutputTokenCount,
                            Model: update.Model),
                    }).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            if (stream is not null)
            {
                try
                {
                    await stream.DisposeAsync().ConfigureAwait(false);
                }
                catch (Exception) when (!token.IsCancellationRequested)
                {
                    // Disposal of an already failed response carries no additional information.
                }
            }
        }

        if (messageId is { } id)
        {
            await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.MessageCompleted, MessageId: id)).ConfigureAwait(false);
        }

        if (failure is not null)
        {
            return new(text.ToString(), [], received, tokens, failure);
        }

        // Tool proposals are only accepted from a complete stream that ended with the tool_calls terminal reason.
        if (finish is null)
        {
            return new(text.ToString(), [], received, tokens, OpenAiFailureCodes.IncompleteResponse);
        }

        if (finish == ChatFinishReason.Stop)
        {
            return calls.Count == 0
                ? new(text.ToString(), [], received, tokens, null)
                : new(text.ToString(), [], received, tokens, OpenAiFailureCodes.ProviderProtocolViolation);
        }

        if (finish == ChatFinishReason.Length)
        {
            return new(text.ToString(), [], received, tokens, OpenAiFailureCodes.ResponseTruncated);
        }

        if (finish == ChatFinishReason.ContentFilter)
        {
            return new(text.ToString(), [], received, tokens, OpenAiFailureCodes.ContentFiltered);
        }

        if (finish != ChatFinishReason.ToolCalls || calls.Count == 0)
        {
            return new(text.ToString(), [], received, tokens, OpenAiFailureCodes.ProviderProtocolViolation);
        }

        var proposals = new List<OpenAiProposedCall>(calls.Count);
        foreach (var builder in calls.Values)
        {
            if (string.IsNullOrEmpty(builder.NativeId) || builder.NativeId.Length > 256 || proposals.Any(item => item.NativeId == builder.NativeId))
            {
                return new(text.ToString(), [], received, tokens, OpenAiFailureCodes.ProviderProtocolViolation);
            }

            proposals.Add(await ProposeAsync(turn, builder, tools).ConfigureAwait(false));
        }

        return new(text.ToString(), proposals, received, tokens, null);
    }

    /// <summary>
    /// Emits <see cref="AgentEventKind.ToolRequested"/> only for a complete call to an announced tool with a JSON object
    /// argument. Anything else is answered locally with a fixed failure payload and never reaches the registry; an
    /// accepted call is still resolved and authorized by the runtime and registry, not by the model name.
    /// </summary>
    private static async Task<OpenAiProposedCall> ProposeAsync(OpenAiActiveTurn turn, OpenAiCallBuilder builder, OpenAiToolCatalog tools)
    {
        var name = builder.Name ?? string.Empty;
        var arguments = builder.Arguments.ToString();
        if (!tools.Contains(name))
        {
            return new(builder.NativeId!, SafeName(name), "{}", null, OpenAiProposedCall.Rejection("UnknownTool"));
        }

        string canonical;
        try
        {
            using var document = JsonDocument.Parse(arguments.Length == 0 ? "{}" : arguments);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return new(builder.NativeId!, name, "{}", null, OpenAiProposedCall.Rejection("InvalidToolArguments"));
            }

            canonical = document.RootElement.GetRawText();
        }
        catch (JsonException)
        {
            return new(builder.NativeId!, name, "{}", null, OpenAiProposedCall.Rejection("InvalidToolArguments"));
        }

        var callId = AgentToolCallId.New();
        // Registered before publication so an immediate result finds its pending call. The producer keeps its own
        // reference: an answer removes the entry (answerable once) without racing the wait below.
        var pending = new OpenAiPendingCall(builder.NativeId!);
        turn.Pending[callId] = pending;
        await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.ToolRequested, ToolCallId: callId, ToolName: name,
            ArgumentsJson: canonical)).ConfigureAwait(false);
        return new(builder.NativeId!, name, canonical, pending, null);
    }

    private static async Task<AgentMessageId> StartMessageAsync(OpenAiActiveTurn turn)
    {
        var id = AgentMessageId.New();
        await turn.EmitAsync(new AgentProviderEvent(AgentEventKind.MessageStarted, MessageId: id)).ConfigureAwait(false);
        return id;
    }

    /// <summary>The assistant message must echo the call; an unknown model name is replaced by a neutral token.</summary>
    private static string SafeName(string name) =>
        name.Length is > 0 and <= 64 && name.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') ? name : "unknown_tool";
}
