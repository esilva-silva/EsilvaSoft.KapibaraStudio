using System.Text.Json;
using System.Threading.Channels;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Codex;

internal sealed class FakeConnection(string authMode, bool nativeWork = false) : ICodexAppServerConnection
{
    private readonly Channel<CodexAppServerInboundMessage> _messages = Channel.CreateUnbounded<CodexAppServerInboundMessage>();
    private string? _threadId;
    private int _threadSequence;
    private int _turnSequence;
    private readonly List<(string Method, JsonElement Parameters)> _requests = [];

    public IReadOnlyList<(string Method, JsonElement Parameters)> Requests => _requests;

    public IAsyncEnumerable<CodexAppServerInboundMessage> Messages => _messages.Reader.ReadAllAsync();

    public Task<JsonElement> RequestAsync(string method, object? parameters = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var parameterDoc = JsonDocument.Parse(JsonSerializer.Serialize(parameters ?? new { }));
        var captured = parameterDoc.RootElement.Clone();
        _requests.Add((method, captured));
        return Task.FromResult(method switch
        {
            "initialize" => Parse("{\"userAgent\":\"fake\"}"),
            "account/read" => Parse(authMode == "chatgpt"
                ? "{\"requiresOpenaiAuth\":true,\"account\":{\"type\":\"chatgpt\",\"email\":\"private@example.invalid\",\"planType\":\"pro\"}}"
                : "{\"requiresOpenaiAuth\":true,\"account\":{\"type\":\"apiKey\"}}"),
            "model/list" => Parse("{\"data\":[{\"model\":\"gpt-6-sol\",\"id\":\"gpt-6-sol\"}]}"),
            "thread/start" => StartThread(),
            "thread/resume" => ResumeThread(captured),
            "turn/start" => StartTurn(),
            "turn/interrupt" => Parse("{}"),
            _ => throw new InvalidOperationException("Unexpected fake App Server request."),
        });
    }

    public Task NotifyAsync(string method, object? parameters = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task RespondAsync(JsonElement id, object? result, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RespondErrorAsync(JsonElement id, int code, string message, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public ValueTask DisposeAsync()
    {
        _messages.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }

    private JsonElement StartThread()
    {
        _threadId = $"thread-{++_threadSequence}";
        return Parse(JsonSerializer.Serialize(new { thread = new { id = _threadId } }));
    }

    private JsonElement ResumeThread(JsonElement parameters)
    {
        _threadId = parameters.GetProperty("threadId").GetString();
        return Parse(JsonSerializer.Serialize(new { thread = new { id = _threadId } }));
    }

    private JsonElement StartTurn()
    {
        var turnId = $"turn-{++_turnSequence}";
        if (nativeWork)
        {
            _messages.Writer.TryWrite(Message("item/started", new
            {
                threadId = _threadId, turnId, item = new { id = "command-1", type = "commandExecution", status = "inProgress" },
            }));
        }
        _messages.Writer.TryWrite(Message("item/agentMessage/delta", new { threadId = _threadId, turnId, delta = "Olá Codex" }));
        _messages.Writer.TryWrite(Message("turn/completed", new { threadId = _threadId, turnId, turn = new { id = turnId, status = "completed" } }));
        return Parse(JsonSerializer.Serialize(new { turn = new { id = turnId, status = "inProgress" } }));
    }

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static CodexAppServerInboundMessage Message(string method, object parameters) =>
        new(method, Parse(JsonSerializer.Serialize(parameters)), null);
}
