using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

/// <summary>The bridge that lets an external generator talk to the v2 tools: same messages as the dataset, and no way out of the plan.</summary>
[TestFixture]
public sealed class ToolBridgeCommandTests
{
    private static readonly string[] CapturedTools = ["summarize_results", "get_results", "get_diagnostics", "mongo_reference"];

    // The bridge keeps the arguments as written, as the session keeps the model's text; the dataset writes them unescaped.
    private static readonly JsonSerializerOptions Relaxed = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static string RepositoryRoot
    {
        get
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
                if (File.Exists(Path.Combine(directory.FullName, "AGENTS.md"))) return directory.FullName;
            throw new DirectoryNotFoundException("Checkout não encontrado.");
        }
    }

    private static JsonNode Domain() => JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryRoot, ToolFormatDataset.DefaultDomain)))!;

    private static async Task<List<JsonObject>> RunAsync(params JsonObject[] requests)
    {
        using var input = new StringReader(string.Join('\n', requests.Select(static request => request.ToJsonString(Relaxed))));
        await using var output = new StringWriter();
        Assert.That(await ToolBridgeCommand.RunAsync("ocean-fp16", input, output), Is.Zero);
        return [.. output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(static line => JsonNode.Parse(line)!.AsObject())];
    }

    private static JsonObject Open(string message, string? buffer = null) => new()
    {
        ["op"] = "open", ["id"] = "c", ["domain"] = Domain(), ["collection"] = "pedidos", ["message"] = message, ["buffer"] = buffer,
    };

    private static JsonObject Call(string tool, JsonObject? arguments = null) => new()
    {
        ["op"] = "call", ["id"] = "c", ["tool"] = tool, ["arguments"] = arguments ?? [],
    };

    [Test]
    public async Task EveryStepPromptIsTheOneTheDatasetExports()
    {
        var domain = ToolFormatDatasetDomains.ReadDomains(RepositoryRoot, null).Main;
        var item = ToolFormatDataset.Cases(domain, AgentModelProfiles.Ocean).Single(value => value.Record.Task == "validar-e-propor");
        var record = item.Record;
        var open = Open(item.UserMessage, item.Metadata!.Workspace!.Buffer);
        open["tools"] = new JsonArray([.. record.Tools.EnumerateArray().Select(tool => (JsonNode?)tool.GetProperty("function").GetProperty("name").GetString())]);
        var calls = record.Messages.Where(static message => message.Role == "assistant").SkipLast(1)
            .Select(static message => JsonNode.Parse(message.Content["<tool_call>".Length..^"</tool_call>".Length])!)
            .Select(static call => Call(call["name"]!.GetValue<string>(), call["arguments"]!.DeepClone().AsObject()));

        var answers = await RunAsync([open, .. calls]);

        var steps = ToolFormatExport.Steps(record, out _);
        Assert.Multiple(() =>
        {
            Assert.That(answers, Has.Count.EqualTo(record.ToolCalls + 1));
            Assert.That(JsonNode.DeepEquals(answers[0]["tools"], JsonNode.Parse(record.Tools.GetRawText())), Is.True, "catálogo");
            foreach (var step in steps)
                Assert.That(answers[step.Step - 1]["messages"]!.AsArray().Select(static message => (message!["role"]!.GetValue<string>(), message["content"]!.GetValue<string>())),
                    Is.EqualTo(step.Prompt.Select(static message => (message.Role, message.Content))), step.Id);
        });
    }

    [Test]
    public async Task AProposalGivesBackItsWholeTextOnlyInTheCallThatMadeIt()
    {
        var answers = await RunAsync(Open("Mostre 5.", "db.pedidos.find({}).limit(10)\n"),
            Call("propose_file_edit", new() { ["edits"] = new JsonArray(new JsonObject { ["old_text"] = ".limit(10)", ["new_text"] = ".limit(5)" }) }),
            Call("describe_target"));

        Assert.Multiple(() =>
        {
            Assert.That(answers[1]["proposed"]!.GetValue<string>(), Is.EqualTo("db.pedidos.find({}).limit(5)\n"));
            Assert.That(answers[1]["content"]!.GetValue<string>(), Does.Contain("registered").And.Not.Contain("limit(5)"));
            Assert.That(answers[2].ContainsKey("proposed"), Is.False);
        });
    }

    [Test]
    public async Task CapturedDocumentsFollowTheRequestedFormat()
    {
        async Task<JsonObject> Read(string format)
        {
            var open = Open("Quais?");
            open["format"] = format;
            open["tools"] = new JsonArray([.. CapturedTools.Select(static tool => (JsonNode?)tool)]);
            open["execution"] = new JsonObject { ["documents"] = JsonNode.Parse("""[{"_id":1,"n":2},{"_id":2,"n":3},{"_id":3,"n":4}]""") };
            return (await RunAsync(open, Call("get_results")))[1];
        }

        var toon = await Read("toon");
        var json = await Read("json");
        Assert.Multiple(() =>
        {
            Assert.That(toon["format"]!.GetValue<string>(), Is.EqualTo("toon"));
            Assert.That(toon["content"]!.GetValue<string>(), Does.StartWith("ok: true").And.Contain("results[3]"));
            Assert.That(JsonNode.Parse(json["content"]!.GetValue<string>())!["data"]!["results"]!.AsArray(), Has.Count.EqualTo(3));
        });
    }

    [Test]
    public async Task AnInventedNameIsCorrectedOnceAndAnOldNameIsRefused()
    {
        var invented = await RunAsync(Open("Quais campos?"), Call("read_schema"), Call("read_schema"), Call("describe_target"));
        var old = await RunAsync(Open("Quais campos?"), Call("get_workspace_context"));
        Assert.Multiple(() =>
        {
            Assert.That(invented[1]["errorCode"]!.GetValue<string>(), Is.EqualTo("UnknownTool"));
            Assert.That(invented[2]["refused"]!.GetValue<string>(), Is.EqualTo("OutsideTurnPlan"));
            Assert.That(invented[3]["error"]!.GetValue<string>(), Does.Contain("terminou"));
            Assert.That(old[1]["refused"]!.GetValue<string>(), Is.EqualTo("OutsideTurnPlan"));
        });
    }

    [Test]
    public async Task ABadRequestIsAnsweredAndTheNextOnesStillRun()
    {
        var foreign = Open("Quais campos?");
        foreign["domain"]!["database"] = "producao";
        var answers = await RunAsync(new JsonObject { ["op"] = "apagar", ["id"] = "x" }, foreign, Call("describe_target"), Open("Quais campos?"));
        Assert.Multiple(() =>
        {
            Assert.That(answers.Take(3).Select(static answer => answer.ContainsKey("error")), Is.All.True);
            Assert.That(answers[3]["announced"]!.AsArray(), Is.Not.Empty);
        });
    }
}
