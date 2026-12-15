using System.ComponentModel;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Valida o plano e a autenticação da CLI, coordena o processo do turno e publica o resultado na sessão de origem.</summary>
internal sealed class ClaudeCodeTurnRunner(
    ClaudeCodeAgentProvider provider,
    ClaudeCodeAgentProviderOptions options,
    ClaudeCodeLaunchProfile profile,
    Func<ClaudeCodeTurnSetup, ClaudeCodeTurnInput, CancellationToken,
        Task<(string? Error, ClaudeCodeTurnSetup Setup, AgentMcpChannelStatus? Status)>> prepareMcpChannelAsync,
    Action publishPendingNotice,
    Action<ClaudeCodeTurnContext> startFallbackSession,
    Action<ClaudeCodeTurnContext, ClaudeCodeTurnSummary, bool?, bool> completeTurn)
{
    private const string NoConversationMarker = "No conversation found";

    internal async Task ProduceTurnAsync(ClaudeCodeTurnContext turn, ClaudeCodeTurnInput input, ChannelWriter<AgentProviderEvent> writer)
    {
        ClaudeCodeStreamTranslator? translator = null;
        AgentMcpChannelStatus? mcpStatus = null;
        string? error = null;
#if DEBUG
        var stage = "Validation";
#endif
        var resultReceived = false;
        var discarded = 0;
        int? processExitCode = null;
        // Prazo esgotado também encerra a árvore; o cancelamento do usuário já a encerra em ClaudeCodeTurnContext.Cancel.
        using var killOnDeadline = turn.WorkToken.Register(static state => ((ClaudeCodeTurnContext)state!).KillProcessTree(), turn);
        try
        {
            error = Validate(input, out var setup);
            ClaudeCodeLaunchProfile? turnProfile = null;
            if (error is null)
            {
                // O --settings do turno (ask/deny/allow do plano) também vai para o auth status preventivo: o init só
                // chega depois da primeira mensagem (H-21), então o método efetivo é verificado com o mesmo binário, env,
                // cwd e flags globais antes de qualquer escrita no stdin.
#if DEBUG
                stage = "AuthenticationCheck";
#endif
                turnProfile = profile with { SettingsJson = setup!.SettingsJson };
                error = await provider.CheckTurnPreconditionsAsync(turnProfile, turn.WorkToken).ConfigureAwait(false);
            }

            if (error is null)
            {
#if DEBUG
                stage = "McpProvisioning";
#endif
                (error, setup, mcpStatus) = await prepareMcpChannelAsync(setup!, input, turn.WorkToken).ConfigureAwait(false);
            }

            if (error is null)
            {
#if DEBUG
                stage = "Process";
#endif
                publishPendingNotice();
                var line = ClaudeCodeUserMessage.BuildUserMessageLine(input.UserMessage, input.AuthorizedContext, input.Attachments);
                translator = NewTranslator(turn, setup!);
                (error, resultReceived, discarded, processExitCode) = await RunProcessAsync(turn, turnProfile!, setup!, input.SystemPrompt!, translator,
                    line, writer).ConfigureAwait(false);
                if (error == ClaudeCodeErrorCodes.SessionNotFound && turn.PersistedResume && !translator.InitValidated &&
                    !turn.WorkToken.IsCancellationRequested)
                {
                    // A sessão persistida não existe mais na CLI (falha antes do modelo, sem init): continua numa sessão
                    // nova, uma única vez, com aviso visível. O contexto anterior do lado da CLI não é transportado.
                    startFallbackSession(turn);
#if DEBUG
                    stage = "ResumeFallback";
#endif
                    translator = NewTranslator(turn, setup!);
                    int retryDiscarded;
                    (error, resultReceived, retryDiscarded, processExitCode) = await RunProcessAsync(turn, turnProfile!, setup!, input.SystemPrompt!,
                        translator, line, writer).ConfigureAwait(false);
                    discarded += retryDiscarded;
                }

                if (error == ClaudeCodeErrorCodes.ExecutionError && resultReceived && !turn.WorkToken.IsCancellationRequested)
                {
                    // A sessão OAuth pode expirar entre o auth status preventivo e a resposta do modelo. Consulte
                    // novamente apenas a CLI oficial; um estado não autenticado explica o erro genérico sem ler
                    // credenciais, stderr ou o texto da resposta e sem tentar a modalidade API.
                    var currentAuth = await provider.CheckTurnPreconditionsAsync(turnProfile!, turn.WorkToken)
                        .ConfigureAwait(false);
                    if (currentAuth == ClaudeCodeErrorCodes.NotLoggedIn)
                    {
                        error = ClaudeCodeErrorCodes.AuthenticationFailed;
                    }
                }
            }
        }
        catch (OperationCanceledException) when (turn.UserToken.IsCancellationRequested || turn.WorkToken.IsCancellationRequested)
        {
            // Tratado abaixo pela precedência cancelamento > prazo > erro.
        }
        catch (Exception)
        {
            error = ClaudeCodeErrorCodes.ProviderFailure;
        }
        finally
        {
            AgentTurnOutcome outcome;
            if (resultReceived)
            {
                outcome = error is null ? AgentTurnOutcome.Completed : AgentTurnOutcome.Failed;
            }
            else if (turn.UserToken.IsCancellationRequested)
            {
                // Árvore encerrada pelo cancelamento: o que a CLI já executou não é desfeito nem confirmado. Antes de o
                // prompt sair, nada foi enviado e o cancelamento é limpo.
                outcome = turn.PromptSent ? AgentTurnOutcome.OutcomeUnknown : AgentTurnOutcome.Cancelled;
                error = null;
            }
            else if (turn.WorkToken.IsCancellationRequested)
            {
                outcome = AgentTurnOutcome.TimedOut;
                error = ClaudeCodeErrorCodes.TurnTimeout;
            }
            else
            {
                outcome = error is null ? AgentTurnOutcome.Completed : AgentTurnOutcome.Failed;
            }

            if (error is not null)
            {
#if DEBUG
                ClaudeCodeDebugLog.TurnFailure(provider.System, options.DebugLogDirectory, error, stage, resultReceived, discarded, processExitCode);
#endif
                await EmitErrorAsync(writer, turn, error).ConfigureAwait(false);
            }

            var result = translator?.Result;
            completeTurn(turn, new ClaudeCodeTurnSummary(
                    outcome, error, turn.Resume, result?.TotalCostUsd, result?.InputTokens, result?.OutputTokens, result?.NumTurns,
                    result?.PermissionDenials ?? 0, result?.TerminalReason, translator?.ApiRetries ?? 0, translator?.LastApiRetryCategory,
                    translator?.NativeToolCalls ?? 0, discarded, translator?.ObservedModel)
                {
                    ProductToolCalls = translator?.ProductToolCalls ?? 0,
                    McpStatus = mcpStatus,
                    ResumeFallback = turn.ResumeFallback,
                },
                translator?.InitValidated,
                error == ClaudeCodeErrorCodes.SessionNotFound);
            writer.TryComplete();
        }
    }

    private ClaudeCodeStreamTranslator NewTranslator(ClaudeCodeTurnContext turn, ClaudeCodeTurnSetup setup) =>
#if DEBUG
        new(turn.CliSessionId, options.MinimumVersion, profile.Model, setup, provider.System, options.DebugLogDirectory,
            effectiveAuthentication: profile.EffectiveAuthentication);
#else
        new(turn.CliSessionId, options.MinimumVersion, profile.Model, setup, effectiveAuthentication: profile.EffectiveAuthentication);
#endif

    /// <summary>Validação sem processo: plano, prompt de sistema, mensagem e tamanho (mensagem + contexto + anexos).</summary>
    private string? Validate(ClaudeCodeTurnInput input, out ClaudeCodeTurnSetup? setup)
    {
        if (!ClaudeCodeTurnSetup.TryCreate(input.Plan, input.Permissions, profile, out setup, out var planError))
        {
            return planError;
        }

        if (!ClaudeCodeCommandLine.IsSafeSystemPrompt(input.SystemPrompt))
        {
            return ClaudeCodeErrorCodes.SystemPromptInvalid;
        }

        if (string.IsNullOrWhiteSpace(input.UserMessage))
        {
            return ClaudeCodeErrorCodes.EmptyMessage;
        }

        long total = input.UserMessage.Length + (input.AuthorizedContext?.Length ?? 0);
        foreach (var attachment in input.Attachments)
        {
            if (attachment?.Content is null || attachment.DisplayName is null || !Enum.IsDefined(attachment.Kind))
            {
                return ClaudeCodeErrorCodes.TurnPlanInvalid;
            }

            total += attachment.Content.Length;
        }

        return total > options.MaxUserInputChars ? ClaudeCodeErrorCodes.InputTooLarge : null;
    }

    private async Task<(string? Error, bool ResultReceived, int Discarded, int? ExitCode)> RunProcessAsync(
        ClaudeCodeTurnContext turn, ClaudeCodeLaunchProfile turnProfile, ClaudeCodeTurnSetup setup, string systemPrompt,
        ClaudeCodeStreamTranslator translator, string messageLine, ChannelWriter<AgentProviderEvent> writer)
    {
        var arguments = ClaudeCodeCommandLine.TurnArguments(turnProfile, options.MaxTurns, turn.CliSessionId, turn.Resume, setup, systemPrompt);
        IClaudeCodeProcess process;
        try
        {
            process = provider.System.Start(turnProfile.ExecutablePath, arguments, turnProfile.WorkingDirectory, options.MaxStderrBytes);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or IOException or UnauthorizedAccessException)
        {
            return (ClaudeCodeErrorCodes.StartFailed, false, 0, null);
        }

        await using (process.ConfigureAwait(false))
        {
            // Associado antes de escrever: um cancelamento concorrente encerra a árvore sem esperar o stdin.
            turn.Attach(process);
            turn.WorkToken.ThrowIfCancellationRequested();
            // O provisionamento MCP e a criação do filho podem ter levado tempo. Revalidar imediatamente antes do
            // stdin evita enviar sob um método que mudou depois da primeira consulta, sem tocar na credencial.
            var authenticationError = await provider.CheckTurnPreconditionsAsync(turnProfile, turn.WorkToken).ConfigureAwait(false);
            if (authenticationError is not null)
            {
                process.KillTree();
                return (authenticationError, false, 0, process.ExitCode);
            }
            turn.PromptSent = true;
            try
            {
                await process.StandardInput.WriteAsync(messageLine.AsMemory(), turn.WorkToken).ConfigureAwait(false);
                await process.StandardInput.FlushAsync(turn.WorkToken).ConfigureAwait(false);
            }
            catch (IOException)
            {
                // A CLI saiu antes de ler a mensagem; o stdout diz o motivo (ou o fim prematuro vira erro).
            }

            var reader = new ClaudeCodeLineReader(process.StandardOutput, options.MaxLineBytes, options.MaxTurnOutputBytes);
            var events = new List<AgentProviderEvent>(8);
            var discarded = 0;
            while (true)
            {
                var read = await reader.ReadAsync(turn.WorkToken).ConfigureAwait(false);
                events.Clear();
                switch (read.Kind)
                {
                    case LineReadKind.Line:
                        var step = translator.Translate(read.Text!, events);
                        await PublishAsync(writer, turn, events).ConfigureAwait(false);
                        switch (step.Kind)
                        {
                            case TranslationKind.Invalid when ++discarded > options.MaxDiscardedLines:
                                process.KillTree();
                                return (ClaudeCodeErrorCodes.ProtocolViolation, false, discarded, process.ExitCode);
                            case TranslationKind.Abort:
                                process.KillTree();
                                return (step.ErrorCode, false, discarded, process.ExitCode);
                            case TranslationKind.Result:
                                await FinishProcessAsync(process).ConfigureAwait(false);
                                var resultExitCode = process.ExitCode;
                                var resultError = translator.ResultErrorCode();
                                if (resultError == ClaudeCodeErrorCodes.ExecutionError && StderrSaysSessionMissing(process))
                                {
                                    resultError = ClaudeCodeErrorCodes.SessionNotFound;
                                }

                                return (resultError, true, discarded, resultExitCode);
                        }

                        break;
                    case LineReadKind.Oversized or LineReadKind.InvalidEncoding:
                        if (++discarded > options.MaxDiscardedLines)
                        {
                            process.KillTree();
                            return (ClaudeCodeErrorCodes.ProtocolViolation, false, discarded, process.ExitCode);
                        }

                        break;
                    case LineReadKind.TotalLimitExceeded:
                        process.KillTree();
                        return (ClaudeCodeErrorCodes.OutputLimitExceeded, false, discarded, process.ExitCode);
                    default:
                        // Fim do stdout sem result: processo encerrado (crash, kill) ou saída truncada.
                        translator.CloseOpenMessages(events);
                        await PublishAsync(writer, turn, events).ConfigureAwait(false);
                        turn.WorkToken.ThrowIfCancellationRequested();
                        var exited = await process.WaitForExitAsync(options.ExitTimeout).ConfigureAwait(false);
                        if (!exited)
                        {
                            process.KillTree();
                        }

                        turn.WorkToken.ThrowIfCancellationRequested();
                        var exitCode = process.ExitCode;
                        return (StderrSaysSessionMissing(process) ? ClaudeCodeErrorCodes.SessionNotFound
                            : exited && exitCode is not 0 ? ClaudeCodeErrorCodes.ProcessFailed
                            : ClaudeCodeErrorCodes.StreamIncomplete, false, discarded, exitCode);
                }
            }
        }
    }

    /// <summary>Depois do result: fecha o stdin e espera o término; se a CLI não sair, encerra a árvore.</summary>
    private async Task FinishProcessAsync(IClaudeCodeProcess process)
    {
        try
        {
            process.StandardInput.Close();
        }
        catch (IOException)
        {
        }

        if (!await process.WaitForExitAsync(options.ExitTimeout).ConfigureAwait(false))
        {
            process.KillTree();
        }
    }

    // O stderr só é consultado por um marcador fixo; seu conteúdo nunca vai para eventos, logs ou exceções.
    private static bool StderrSaysSessionMissing(IClaudeCodeProcess process) =>
        process.StderrSnapshot.Contains(NoConversationMarker, StringComparison.Ordinal);

    private static async Task PublishAsync(ChannelWriter<AgentProviderEvent> writer, ClaudeCodeTurnContext turn, List<AgentProviderEvent> events)
    {
        foreach (var item in events)
        {
            await writer.WriteAsync(item, turn.UserToken).ConfigureAwait(false);
        }
    }

    private static async Task EmitErrorAsync(ChannelWriter<AgentProviderEvent> writer, ClaudeCodeTurnContext turn, string code)
    {
        if (turn.UserToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            await writer.WriteAsync(new AgentProviderEvent(AgentEventKind.AgentError, code), turn.UserToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (ChannelClosedException)
        {
        }
    }
}
