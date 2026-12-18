using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Package 6 of kapibara-tools-v2: the invalid-call answer and the history compaction.</summary>
public sealed class LocalAgentProtocolV2Tests
{
    private const string Tools = """
        [{"type":"function","function":{"name":"find_fields","parameters":{"type":"object","properties":{"query":{"type":"string"},"limit":{"type":"integer"}},"required":["query","limit"]}}},
         {"type":"function","function":{"name":"describe_target","parameters":{"type":"object","properties":{"collection":{"type":"string"}}}}}]
        """;

    [Test]
    public void AnInvalidCallIsAnsweredWithAValidCallOfAnAnnouncedTool()
    {
        var answer = LocalAgentToolResponseV2.InvalidToolCall(Tools, 4096);
        var error = JsonNode.Parse(answer)!["error"]!;

        Assert.Multiple(() =>
        {
            Assert.That(error["code"]!.GetValue<string>(), Is.EqualTo("InvalidToolCallFormat"));
            Assert.That(error["expected"]!.ToJsonString(), Is.EqualTo("{\"name\":\"describe_target\",\"arguments\":{}}"),
                "a primeira tool que não exige argumento");
            Assert.That(error["hint"]!.GetValue<string>(), Does.Contain("tool_call"));
            Assert.That(LocalAgentToolResponseV2.IsControlTokenSafe(answer), Is.True, "o exemplo nunca traz as tags");
        });
    }

    [Test]
    public void WithoutAToolFreeOfArgumentsTheExampleFillsTheRequiredOnes()
    {
        const string required = """[{"type":"function","function":{"name":"find_fields","parameters":{"type":"object","properties":{"query":{"type":"string"},"limit":{"type":"integer"}},"required":["query","limit"]}}}]""";

        var error = JsonNode.Parse(LocalAgentToolResponseV2.InvalidToolCall(required, 4096))!["error"]!;
        var none = JsonNode.Parse(LocalAgentToolResponseV2.InvalidToolCall("[]", 4096))!["error"]!;

        Assert.Multiple(() =>
        {
            Assert.That(error["expected"]!.ToJsonString(), Is.EqualTo("{\"name\":\"find_fields\",\"arguments\":{\"query\":\"...\",\"limit\":1}}"));
            Assert.That(none["expected"], Is.Null);
            Assert.That(none["hint"]!.GetValue<string>(), Does.Contain("Responda só com texto"));
        });
    }

    [Test]
    public void AnAnswerThatDoesNotFitKeepsTheCode()
    {
        Assert.That(LocalAgentToolResponseV2.InvalidToolCall(Tools, 80), Is.EqualTo("{\"ok\":false,\"cut\":false,\"next\":null,\"error\":{\"code\":\"InvalidToolCallFormat\"}}"));
    }

    private static ModelChatMessage Call(string tool) => new("assistant", "<tool_call>{\"name\":\"" + tool + "\",\"arguments\":{}}</tool_call>");

    [Test]
    public void ToolResultsOlderThanTheLastTwoAreElided()
    {
        List<ModelChatMessage> history =
        [
            new("user", "pergunta"),
            Call("get_results"), new("tool", "ok: true\ncut: true\nnext: null\ndata:\n  results[2]{a}:\n    1\n    2"),
            Call("validate_query"), new("tool", "{\"ok\":false,\"cut\":false,\"next\":null,\"error\":{\"code\":\"InvalidArguments\"}}"),
            new("assistant", "sem chamada"), new("tool", "{\"error\":\"InvalidToolCallFormat\"}"),
            Call("get_results"), new("tool", "{\"ok\":true,\"cut\":false,\"next\":null,\"data\":{}}"),
            Call("find_fields"), new("tool", "{\"ok\":true,\"cut\":false,\"next\":null,\"data\":{\"fields\":[]}}"),
        ];

        var compacted = LocalAgentPromptBuilder.CompactToolHistory(history);

        Assert.Multiple(() =>
        {
            Assert.That(compacted.Where(message => message.Role == "tool").Select(message => message.Content), Is.EqualTo(new[]
            {
                "{\"ok\":true,\"elided\":true,\"tool\":\"get_results\"}",
                "{\"ok\":false,\"elided\":true,\"tool\":\"validate_query\"}",
                "{\"ok\":false,\"elided\":true}",
                history[8].Content,
                history[10].Content,
            }));
            Assert.That(compacted.Where(message => message.Role != "tool"), Is.EqualTo(history.Where(message => message.Role != "tool")));
            Assert.That(LocalAgentPromptBuilder.CompactToolHistory(history), Is.EqualTo(compacted), "determinística");
            Assert.That(history[2].Content, Does.StartWith("ok: true"), "o histórico não muda");
        });
    }

    [Test]
    public void TwoToolResultsOrFewerAreKeptAsTheyAre()
    {
        List<ModelChatMessage> history = [new("user", "p"), Call("get_results"), new("tool", "{\"ok\":true}"), Call("get_results"), new("tool", "{\"ok\":true}")];

        Assert.That(LocalAgentPromptBuilder.CompactToolHistory(history), Is.SameAs(history));
    }
}
