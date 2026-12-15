using System.ClientModel.Primitives;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.OpenAi;


/// <summary>Builds Chat Completions chunks in the documented SSE shape.</summary>
internal static class Sse
{
    public static string Text(params string[] fragments) =>
        Stream(fragments.Select(static (fragment, index) => Delta(index == 0
            ? new { role = "assistant", content = fragment }
            : (object)new { content = fragment })).Append(Finish("stop")).ToArray());

    public static string ToolCall(string nativeId, string name, params string[] argumentFragments) =>
        Stream(argumentFragments.Select((fragment, index) => Delta(new
        {
            tool_calls = new[]
            {
                index == 0
                    ? (object)new { index = 0, id = nativeId, type = "function", function = new { name, arguments = fragment } }
                    : new { index = 0, function = new { arguments = fragment } },
            },
        })).Append(Finish("tool_calls")).ToArray());

    public static string Stream(params string[] chunks) =>
        string.Concat(chunks.Select(static chunk => "data: " + chunk + "\n\n")) + "data: [DONE]\n\n";

    public static string Delta(object delta) => Chunk(new[] { new { index = 0, delta, finish_reason = (string?)null } });

    public static string Finish(string reason) => Chunk(new[] { new { index = 0, delta = new { }, finish_reason = reason } });

    public static string Usage(long total) => JsonSerializer.Serialize(new
    {
        id = "chatcmpl-fixture",
        @object = "chat.completion.chunk",
        created = 1760000000,
        model = "fixture-model",
        choices = Array.Empty<object>(),
        usage = new { prompt_tokens = total / 2, completion_tokens = total - total / 2, total_tokens = total },
    });

    private static string Chunk(object choices) => JsonSerializer.Serialize(new
    {
        id = "chatcmpl-fixture",
        @object = "chat.completion.chunk",
        created = 1760000000,
        model = "fixture-model",
        choices,
    });
}
