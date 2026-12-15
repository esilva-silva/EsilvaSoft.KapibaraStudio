using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;


internal sealed class CodexSubscriptionAgentSession(ICodexAppServerConnection connection, IAgentToolRegistry? registry,
    string model, AgentSessionOptions options, IAgentWorkspaceDirectoryProbe directories) : IAgentSession
{
    private readonly Lock _gate = new();
    private readonly Dictionary<AgentToolCallId, (JsonElement RequestId, string CallId)> _pendingTools = [];
    private string? _threadId;
    private string? _providerTurnId;
    private string? _toolCatalogFingerprint;
    private AgentTurnId? _activeTurn;
    private bool _disposed;
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);

    public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (request is null || !request.TurnId.IsValid) throw new ArgumentException("Turno inválido.", nameof(request));
        if (request.Plan is null || request.Plan.IsBlocked || request.Plan.NativeTools.Count != 0 ||
            request.Plan.ProductTools is null || request.Plan.ProductTools.Any(n => !IsSafeTool(n, request.Plan)) ||
            (request.Plan.ProductTools.Count > 0 && request.Permissions is null))
        {
            yield return new(AgentEventKind.AgentError, "CodexPolicyUnsupported"); yield break;
        }
        if (await CodexSubscriptionAgentProvider.ReadAccountAsync(connection, cancellationToken).ConfigureAwait(false) is null)
        { yield return new(AgentEventKind.AgentError, "ChatGptAccountRequired"); yield break; }
        if (string.IsNullOrWhiteSpace(request.UserMessage) || request.UserMessage.Length > 64_000)
        { yield return new(AgentEventKind.AgentError, "InputInvalid"); yield break; }

        lock (_gate) { if (_disposed || _activeTurn is not null) throw new InvalidOperationException("Codex session is unavailable."); _activeTurn = request.TurnId; }
        try
        {
            var dynamicTools = BuildTools(request.Plan);
            var catalogFingerprint = FingerprintToolCatalog(dynamicTools);
            var workspace = request.WorkspaceContext?.WorkspaceFolder;
            if (string.IsNullOrWhiteSpace(workspace) || !Path.IsPathFullyQualified(workspace) || !directories.Exists(workspace))
            {
                yield return new(AgentEventKind.AgentError, "CodexWorkspaceRequired");
                yield break;
            }
            var catalogChangedInSession = _threadId is not null &&
                !string.Equals(_toolCatalogFingerprint, catalogFingerprint, StringComparison.Ordinal);
            if (catalogChangedInSession)
            {
                // dynamicTools is bound when a Codex thread starts. There is no verified in-thread update API;
                // never let a permission/schema change continue against a stale model-visible catalog.
                NotifyResumeFallback("CodexToolPolicyChanged");
                _threadId = null;
                _toolCatalogFingerprint = null;
            }

            if (_threadId is null)
            {
                var resumeId = catalogChangedInSession ? null : options.ResumeProviderSessionId;
                var canResume = TryParseResumeHandle(resumeId, out var resumeThreadId, out var previousFingerprint) &&
                    string.Equals(previousFingerprint, catalogFingerprint, StringComparison.Ordinal);
                if (!string.IsNullOrWhiteSpace(resumeId) && !canResume)
                {
                    // Legacy raw IDs and IDs with a changed tool catalog carry no proof that the saved model-visible
                    // tools match today's permissions. Start a clean thread and make the lost context visible.
                    NotifyResumeFallback(TryParseResumeHandle(resumeId, out _, out _) ?
                        "CodexToolPolicyChanged" : "CodexSessionPolicyUnknown");
                }
                if (canResume)
                {
                    try
                    {
                        var resumed = await connection.RequestAsync("thread/resume", new
                        {
                            threadId = resumeThreadId, model, cwd = workspace,
                            approvalPolicy = "on-request", sandbox = "readOnly",
                        }, cancellationToken).ConfigureAwait(false);
                        _threadId = RequiredId(resumed, "thread", "id");
                    }
                    catch (CodexAppServerRpcException)
                    {
                        NotifyResumeFallback("CodexSessionNotFound");
                        _threadId = await StartThreadAsync(model, workspace, dynamicTools, cancellationToken).ConfigureAwait(false);
                    }
                }
                else
                {
                    _threadId = await StartThreadAsync(model, workspace, dynamicTools, cancellationToken).ConfigureAwait(false);
                }
                _toolCatalogFingerprint = catalogFingerprint;
                NotifyEstablished(_threadId, catalogFingerprint);
            }

            var turnStart = await connection.RequestAsync("turn/start", new
            {
                threadId = _threadId,
                cwd = workspace,
                model,
                input = new[] { new { type = "text", text = ComposePrompt(request) } },
                sandboxPolicy = new
                {
                    type = "readOnly",
                    networkAccess = false,
                    access = new { type = "restricted", includePlatformDefaults = false, readableRoots = new[] { workspace } },
                },
                approvalPolicy = "on-request",
            }, cancellationToken).ConfigureAwait(false);
            _providerTurnId = RequiredId(turnStart, "turn", "id");

            var messageId = AgentMessageId.New();
            yield return new(AgentEventKind.MessageStarted, MessageId: messageId);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(Timeout);
            await foreach (var message in connection.Messages.WithCancellation(deadline.Token).ConfigureAwait(false))
            {
                if (message.Method == "item/tool/call" && message.Id is { } dynamicToolRequestId)
                {
                    var toolEvent = QueueToolCall(message, dynamicToolRequestId, request);
                    if (toolEvent is null)
                        await connection.RespondErrorAsync(dynamicToolRequestId, -32602, "Tool call rejected by local policy.", deadline.Token).ConfigureAwait(false);
                    else yield return toolEvent;
                }
                else if (message.Id is { } unexpectedServerRequestId)
                {
                    await connection.RespondErrorAsync(unexpectedServerRequestId, -32601,
                        "Codex native requests are disabled by this integration.", deadline.Token).ConfigureAwait(false);
                    await InterruptProviderTurnAsync(deadline.Token).ConfigureAwait(false);
                    yield return new(AgentEventKind.AgentError, "CodexNativeToolBlocked");
                    yield break;
                }
                else if (message.Method == "item/started" && IsCurrentTurnEvent(message.Parameters) &&
                    IsUnsupportedNativeWork(message.Parameters))
                {
                    await InterruptProviderTurnAsync(deadline.Token).ConfigureAwait(false);
                    yield return new(AgentEventKind.AgentError, "CodexNativeToolBlocked");
                    yield break;
                }
                else if (message.Method == "item/agentMessage/delta" && IsCurrentTurnEvent(message.Parameters) &&
                    message.Parameters.TryGetProperty("delta", out var delta) && delta.ValueKind == JsonValueKind.String)
                    yield return new(AgentEventKind.MessageDelta, delta.GetString(), MessageId: messageId);
                else if (message.Method == "turn/completed" && IsCurrentTurnEvent(message.Parameters))
                {
                    if (message.Parameters.TryGetProperty("turn", out var turn) && turn.TryGetProperty("status", out var status) && status.ValueKind == JsonValueKind.String && status.GetString() == "completed")
                    { yield return new(AgentEventKind.MessageCompleted, MessageId: messageId); yield return new(AgentEventKind.SessionCompleted); }
                    else yield return new(AgentEventKind.AgentError, "CodexTurnFailed");
                    yield break;
                }
            }
            yield return new(AgentEventKind.AgentError, "CodexStreamEnded");
        }
        finally
        {
            lock (_gate)
            {
                _pendingTools.Clear();
                _providerTurnId = null;
                _activeTurn = null;
            }
        }
    }

    public async Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
    {
        (JsonElement RequestId, string CallId) pending;
        lock (_gate)
        {
            if (_activeTurn != result.TurnId || !_pendingTools.Remove(result.ToolCallId, out pending))
                throw new InvalidOperationException("Chamada de tool desconhecida ou expirada.");
        }
        var content = result.Data is { Length: > 0 } data ? new[] { new { type = "inputText", text = data } } : Array.Empty<object>();
        await connection.RespondAsync(pending.RequestId, new { contentItems = content, success = result.Status == AgentToolResultStatus.Succeeded }, cancellationToken).ConfigureAwait(false);
    }

    public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => Task.FromException(new NotSupportedException("Codex não solicita aprovações do runtime; escritas estão bloqueadas neste experimento."));

    public async Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken)
    {
        if (_activeTurn != turnId || _threadId is null || _providerTurnId is null) return;
        try { await connection.RequestAsync("turn/interrupt", new { threadId = _threadId, turnId = _providerTurnId }, cancellationToken).ConfigureAwait(false); }
        catch (Exception) { /* status do cancelamento será OutcomeUnknown */ }
    }

    public AgentTurnCancellationReport GetCancellationReport(AgentTurnId turnId) =>
        _activeTurn == turnId ? AgentTurnCancellationReport.MayHaveTakenEffect : AgentTurnCancellationReport.NotReported;

    public async ValueTask DisposeAsync() { lock (_gate) { if (_disposed) return; _disposed = true; } await connection.DisposeAsync().ConfigureAwait(false); }

    private AgentProviderEvent? QueueToolCall(CodexAppServerInboundMessage message, JsonElement requestId, AgentTurnRequest request)
    {
        if (message.Parameters.ValueKind != JsonValueKind.Object ||
            !message.Parameters.TryGetProperty("tool", out var tool) || tool.ValueKind != JsonValueKind.String || tool.GetString() is not { } name ||
            !request.Plan!.ProductTools.Contains(name, StringComparer.Ordinal) || !IsSafeTool(name, request.Plan) ||
            !message.Parameters.TryGetProperty("arguments", out var args) ||
            !message.Parameters.TryGetProperty("threadId", out var thread) || thread.ValueKind != JsonValueKind.String || thread.GetString() != _threadId ||
            !message.Parameters.TryGetProperty("turnId", out var turn) || turn.ValueKind != JsonValueKind.String || turn.GetString() != _providerTurnId ||
            !message.Parameters.TryGetProperty("callId", out var rawCallId) || rawCallId.ValueKind != JsonValueKind.String ||
            rawCallId.GetString() is not { Length: > 0 and <= 256 } callIdText || callIdText.Any(char.IsControl)) return null;
        var callId = AgentToolCallId.New();
        lock (_gate) _pendingTools.Add(callId, (requestId.Clone(), callIdText));
        return new(AgentEventKind.ToolRequested, ToolCallId: callId, ToolName: name,
            ArgumentsJson: args.ValueKind == JsonValueKind.String ? args.GetString() : args.GetRawText());
    }

    private object[] BuildTools(AgentTurnPlan plan)
    {
        if (plan.ProductTools.Count == 0) return [];
        if (registry is null) throw new InvalidOperationException("Codex product tool registry is unavailable.");
        var result = new List<object>();
        if (plan.ProductTools.Distinct(StringComparer.Ordinal).Count() != plan.ProductTools.Count)
            throw new InvalidDataException("Codex turn plan contains duplicate product tools.");
        foreach (var name in plan.ProductTools)
        {
            if (!IsSafeTool(name, plan) || registry.FindDescriptor(name) is not { } descriptor)
                throw new InvalidDataException("Codex turn plan references an unavailable product tool.");
            var schemaJson = registry.GetInputSchemaJson(name);
            if (schemaJson is null) throw new InvalidDataException("Codex product tool schema is unavailable.");
            try
            {
                using var schema = JsonDocument.Parse(schemaJson, new JsonDocumentOptions { MaxDepth = 16 });
                if (schema.RootElement.ValueKind != JsonValueKind.Object || !schema.RootElement.TryGetProperty("type", out var type) || type.GetString() != "object" ||
                    !schema.RootElement.TryGetProperty("additionalProperties", out var additional) || additional.ValueKind != JsonValueKind.False)
                    throw new InvalidDataException("Codex product tool schema failed validation.");
                result.Add(new { name, description = $"{descriptor.Name} (KapibaraStudio registry)", inputSchema = schema.RootElement.Clone() });
            }
            catch (JsonException) { throw new InvalidDataException("Codex product tool schema is invalid."); }
        }
        return [.. result];
    }

    private bool IsSafeTool(string name, AgentTurnPlan plan) => registry?.FindDescriptor(name) is { Risk: AgentToolRisk.ReadOnly } &&
        plan.ProductTools.Contains(name, StringComparer.Ordinal);

    private static string RequiredId(JsonElement root, string parent, string property) => root.TryGetProperty(parent, out var nested) && nested.TryGetProperty(property, out var value) &&
        value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 and <= 256 } id && !id.Any(char.IsControl) ? id : throw new InvalidDataException("Codex returned an invalid session ID.");

    private bool IsCurrentTurnEvent(JsonElement parameters) => parameters.ValueKind == JsonValueKind.Object &&
        parameters.TryGetProperty("threadId", out var thread) && thread.ValueKind == JsonValueKind.String && thread.GetString() == _threadId &&
        parameters.TryGetProperty("turnId", out var turn) && turn.ValueKind == JsonValueKind.String && turn.GetString() == _providerTurnId;

    private static bool IsUnsupportedNativeWork(JsonElement parameters)
    {
        if (!parameters.TryGetProperty("item", out var item) || item.ValueKind != JsonValueKind.Object) return true;
        if (!item.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String) return true;
        // Unknown and native items fail closed. Dynamic tools are the only delegated operation supported here.
        return type.GetString() is not ("agentMessage" or "reasoning" or "dynamicToolCall");
    }

    private async Task InterruptProviderTurnAsync(CancellationToken cancellationToken)
    {
        if (_threadId is null || _providerTurnId is null) return;
        try
        {
            await connection.RequestAsync("turn/interrupt", new { threadId = _threadId, turnId = _providerTurnId }, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception) { }
    }

    private static bool IsSafeProviderId(string value) => value.Length is > 0 and <= 256 &&
        value.All(static character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.');

    private async Task<string> StartThreadAsync(string modelId, string workspace, object[] dynamicTools,
        CancellationToken cancellationToken)
    {
        var started = await connection.RequestAsync("thread/start", new
        {
            model = modelId, cwd = workspace, approvalPolicy = "on-request", sandbox = "readOnly", dynamicTools,
        }, cancellationToken).ConfigureAwait(false);
        return RequiredId(started, "thread", "id");
    }

    private void NotifyResumeFallback(string noticeCode)
    {
        try
        {
            options.ProviderSessionObserver?.Invoke(new AgentProviderSessionUpdate(options.ConversationId,
                AgentProviderSessionChange.ResumeFallback, null, noticeCode));
        }
        catch (Exception) { }
    }

    private void NotifyEstablished(string threadId, string fingerprint)
    {
        var handle = CreateResumeHandle(threadId, fingerprint);
        try { options.ProviderSessionObserver?.Invoke(new AgentProviderSessionUpdate(options.ConversationId,
            AgentProviderSessionChange.Established, handle)); }
        catch (Exception) { }
    }

    private static string FingerprintToolCatalog(object[] dynamicTools)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(dynamicTools);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static string CreateResumeHandle(string threadId, string fingerprint)
    {
        if (!IsSafeProviderId(threadId) || fingerprint.Length != 64 || fingerprint.Any(static c => !char.IsAsciiHexDigit(c)))
            throw new InvalidDataException("Codex resume metadata failed validation.");
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(threadId)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var handle = $"cs1.{encoded}.{fingerprint}";
        if (handle.Length > 256) throw new InvalidDataException("Codex resume metadata exceeds its storage limit.");
        return handle;
    }

    private static bool TryParseResumeHandle(string? value, out string threadId, out string fingerprint)
    {
        threadId = string.Empty;
        fingerprint = string.Empty;
        if (value is not { Length: > 0 and <= 256 }) return false;
        var parts = value.Split('.');
        if (parts.Length != 3 || parts[0] != "cs1" || parts[1].Length is < 1 or > 344 ||
            parts[2].Length != 64 || parts[2].Any(static c => !char.IsAsciiHexDigit(c))) return false;
        try
        {
            var base64 = parts[1].Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + ((4 - base64.Length % 4) % 4), '=');
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
            if (!IsSafeProviderId(decoded)) return false;
            threadId = decoded;
            fingerprint = parts[2].ToLowerInvariant();
            return true;
        }
        catch (FormatException) { return false; }
    }

    private static string ComposePrompt(AgentTurnRequest request)
    {
        var builder = new System.Text.StringBuilder("KapibaraStudio experimental Codex subscription integration. Use only declared KapibaraStudio registry tools; do not use built-in file, shell, network, or collaboration tools.\n");
        if (!string.IsNullOrWhiteSpace(request.SystemPrompt)) builder.AppendLine(request.SystemPrompt);
        if (!string.IsNullOrWhiteSpace(request.AuthorizedContext)) builder.AppendLine(request.AuthorizedContext);
        foreach (var attachment in request.Attachments)
        {
            builder.Append("\n<attachment kind=\"").Append(attachment.Kind).Append("\" name=\"")
                .Append(attachment.DisplayName.Replace("\"", "'", StringComparison.Ordinal)).AppendLine("\">");
            builder.AppendLine(attachment.Content);
            builder.AppendLine("</attachment>");
        }
        builder.AppendLine().Append(request.UserMessage);
        return builder.ToString();
    }

}
