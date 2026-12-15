using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Anthropic;


/// <summary>Monta streams SSE sintéticos no formato documentado da Messages API.</summary>
internal sealed class SseBuilder
{
    private readonly StringBuilder _body = new();
    private int _index;

    public SseBuilder Start(int inputTokens = 12) => Event("message_start", new
    {
        type = "message_start",
        message = new
        {
            id = "msg_synthetic", type = "message", role = "assistant", model = "claude-opus-5", content = Array.Empty<object>(),
            stop_reason = (string?)null, stop_sequence = (string?)null,
            usage = new { input_tokens = inputTokens, output_tokens = 1 },
        },
    });

    public SseBuilder Text(params string[] fragments)
    {
        var index = _index++;
        Event("content_block_start", new { type = "content_block_start", index, content_block = new { type = "text", text = "" } });
        foreach (var fragment in fragments)
        {
            Event("content_block_delta", new { type = "content_block_delta", index, delta = new { type = "text_delta", text = fragment } });
        }

        return BlockStop(index);
    }

    public SseBuilder Thinking(string signature)
    {
        var index = _index++;
        Event("content_block_start", new
        {
            type = "content_block_start", index, content_block = new { type = "thinking", thinking = "", signature = "" },
        });
        Event("content_block_delta", new { type = "content_block_delta", index, delta = new { type = "signature_delta", signature } });
        return BlockStop(index);
    }

    public SseBuilder ToolUse(string id, string name, params string[] jsonFragments) => ToolUse(id, name, true, jsonFragments);

    public SseBuilder ToolUse(string id, string name, bool close, params string[] jsonFragments)
    {
        var index = _index++;
        Event("content_block_start", new
        {
            type = "content_block_start", index, content_block = new { type = "tool_use", id, name, input = new { } },
        });
        foreach (var fragment in jsonFragments)
        {
            Event("content_block_delta", new
            {
                type = "content_block_delta", index, delta = new { type = "input_json_delta", partial_json = fragment },
            });
        }

        return close ? BlockStop(index) : this;
    }

    public SseBuilder Stop(string reason, int outputTokens = 20)
    {
        Event("message_delta", new
        {
            type = "message_delta", delta = new { stop_reason = reason, stop_sequence = (string?)null },
            usage = new { output_tokens = outputTokens },
        });
        return Event("message_stop", new { type = "message_stop" });
    }

    public SseBuilder Ping() => Event("ping", new { type = "ping" });

    public SseBuilder Error(string type) =>
        Event("error", new { type = "error", error = new { type, message = "synthetic" } });

    public string Build() => _body.ToString();

    private SseBuilder BlockStop(int index) => Event("content_block_stop", new { type = "content_block_stop", index });

    private SseBuilder Event(string name, object data)
    {
        _body.Append("event: ").Append(name).Append('\n').Append("data: ").Append(JsonSerializer.Serialize(data)).Append("\n\n");
        return this;
    }
}
