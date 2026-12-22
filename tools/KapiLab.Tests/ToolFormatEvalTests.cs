using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

/// <summary>
/// Evaluation of the v2 tool-format dataset through the product's agent loop, with a scripted model: the dataset must be the
/// very prompt the session builds, and the scoring must judge answers and trajectories as documented.
/// </summary>
[TestFixture]
public sealed class ToolFormatEvalTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static readonly string[] AutomaticOnly = ["automatic"];
    private static readonly string[] TwoFindFields = ["find_fields", "find_fields"];
    private static readonly string[] SummaryOnly = ["summarize_results"];
    private static readonly string[] TwoValidations = ["validate_query", "validate_query"];
    private const string V1ResultsCall = "<tool_call>{\"name\":\"get_query_results\",\"arguments\":{}}</tool_call>";

    private static string RepositoryRoot
    {
        get
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
                if (File.Exists(Path.Combine(directory.FullName, "AGENTS.md"))) return directory.FullName;
            throw new DirectoryNotFoundException("Checkout não encontrado.");
        }
    }

    private static IReadOnlyList<ToolFormatCase> OceanCases()
    {
        var (main, extra) = ToolFormatDataset.ReadDomains(RepositoryRoot, null);
        return ToolFormatDataset.Cases(main, AgentModelProfiles.Ocean, extra);
    }

    private static LocalModelDefinition Model() => new("fixture", "fixture", Path.GetFullPath("tmp/synthetic-formats-model"), "Qwen3")
    {
        PromptFormat = LocalModelPromptFormats.Qwen3ChatMlTools,
        Capabilities = LocalModelCapabilities.Chat | LocalModelCapabilities.Agent | LocalModelCapabilities.Tools,
        Metadata = new()
        {
            Agent = new(LocalModelPromptFormats.Qwen3ChatMlTools, "chat_template.jinja", "qwen-hermes-json", "kapibara-tools-2026-10", 12, 6144, null),
        },
    };

    private sealed record Harness(LocalAgentPromptCaptureTestsRecordingModelService Model, LocalAgentProvider Provider,
        ToolFormatEval.ToolFormatEvalSettings Settings, ToolFormatEval.FormatDiagnostics Diagnostics);

    private static Harness Create(bool toolResultsV2, Func<int, IEnumerable<GeneratedChunk>> chunks)
    {
        var model = Model();
        var recorder = new LocalAgentPromptCaptureTestsRecordingModelService(model) { Chunks = chunks };
        var settings = new ToolFormatEval.ToolFormatEvalSettings(new() { ModelPath = model.Path, Mode = AutocompleteMode.Ai, ChatEnabled = true });
        var diagnostics = new ToolFormatEval.FormatDiagnostics();
        return new(recorder, ToolFormatEval.Provider(recorder, settings, toolResultsV2, AgentModelProfiles.Ocean, diagnostics), settings, diagnostics);
    }

    private static Task<ToolFormatEvalCaseResult> Run(Harness harness, ToolFormatCase item, bool toolResultsV2 = true) =>
        ToolFormatEval.RunCaseAsync(harness.Provider, harness.Settings, harness.Diagnostics, item, toolResultsV2, AgentModelProfiles.Ocean,
            seed: null, thinking: null, Timeout, CancellationToken.None);

    // The model of the reference trajectory: each step says what the dataset's assistant says.
    private static Func<int, IEnumerable<GeneratedChunk>> Replay(ToolFormatDatasetRecord record)
    {
        var steps = record.Messages.Where(message => message.Role == "assistant").Select(message => message.Content).ToList();
        return index => [new(index < steps.Count ? steps[index] : "", 1, true)];
    }

    [Test]
    public async Task EveryExampleIsExactlyThePromptTheSessionBuilds()
    {
        foreach (var item in OceanCases())
        {
            var record = item.Record;
            var harness = Create(true, Replay(record));

            var result = await Run(harness, item);

            var calls = record.ToolCalls;
            Assert.That(harness.Model.Captured, Has.Count.EqualTo(calls + 1), record.Id);
            for (var step = 0; step <= calls; step++)
            {
                List<ToolFormatDatasetMessage> expected = [.. record.Messages.Take(2 + 2 * step)];
                if (step > 0) expected.Add(record.Messages[1]);
                // The session elides tool results older than the last two (package 6), in the prompt only.
                expected = [.. LocalAgentPromptBuilder.CompactToolHistory([.. expected.Select(message => new ModelChatMessage(message.Role, message.Content))])
                    .Select(message => new ToolFormatDatasetMessage(message.Role, message.Content))];
                var actual = harness.Model.Captured[step].Messages.Select(message => new ToolFormatDatasetMessage(message.Role, message.Content)).ToList();
                Assert.That(actual, Is.EqualTo(expected), $"{record.Id} passo {step}");
            }
            // The export trains on exactly these prompts.
            foreach (var exported in ToolFormatExport.Steps(record, out _))
            {
                Assert.That(exported.Prompt, Is.EqualTo(harness.Model.Captured[exported.Step - 1].Messages
                    .Select(message => new ToolFormatDatasetMessage(message.Role, message.Content))), exported.Id);
                Assert.That(exported.Completion.Single(), Is.EqualTo(record.Messages.Where(message => message.Role == "assistant").ElementAt(exported.Step - 1)), exported.Id);
            }
            Assert.That(JsonNode.DeepEquals(JsonNode.Parse(harness.Model.Captured[0].ToolsJson!), JsonNode.Parse(record.Tools.GetRawText())), Is.True, record.Id);
            Assert.Multiple(() =>
            {
                Assert.That(result.Passed, Is.True, $"{record.Id}: {result.ErrorCode} {result.Answer}");
                Assert.That(result.Answer, Is.EqualTo(record.Messages[^1].Content), record.Id);
                Assert.That(result.ToolCalls.Count + result.UnknownToolCorrections, Is.EqualTo(calls), record.Id);
                Assert.That((result.Normalizations, result.InvalidFormatCorrections), Is.EqualTo((0, 0)), record.Id + ": o dataset escreve chamadas canônicas");
                Assert.That(result.ToolCalls.Where(call => call.FollowedNext is not null), Has.All.Matches<ToolFormatEvalCall>(call => call.FollowedNext == true), record.Id);
            });
        }
    }

    [Test]
    public async Task EnvelopeSlipsAreNormalizedOrCorrectedAndCounted()
    {
        var item = OceanCases().First(candidate => candidate.Record.Id == "produtos-preco-r50-json");
        var steps = item.Record.Messages.Where(message => message.Role == "assistant").Select(message => message.Content).ToList();
        var slipped = steps[0].Replace("<tool_call>", "<tool_call>```json\n", StringComparison.Ordinal)
            .Replace("</tool_call>", "\n```</tool_call> Vou conferir.", StringComparison.Ordinal)
            .Replace("\"arguments\"", "\"parameters\"", StringComparison.Ordinal);
        var normalized = Create(true, index => [new(index == 0 ? slipped : steps[Math.Min(index, steps.Count - 1)], 1, true)]);
        var corrected = Create(true, index => [new(index == 0 ? "<tool_call>{\"name\":\"get_results\"</tool_call>" : steps[Math.Min(index - 1, steps.Count - 1)], 1, true)]);

        var first = await Run(normalized, item);
        var second = await Run(corrected, item);

        Assert.Multiple(() =>
        {
            Assert.That(first.Passed, Is.True, first.Answer);
            Assert.That(first.Normalizations, Is.EqualTo(3), "cerca, parameters e texto depois da chamada");
            Assert.That(second.Passed, Is.True, second.Answer);
            Assert.That(second.InvalidFormatCorrections, Is.EqualTo(1));
            Assert.That(ToolFormatEval.Summarize([first, second]) is { Normalizations: 3, InvalidFormatCorrections: 1 }, Is.True);
            var answer = JsonNode.Parse(corrected.Model.Captured[1].Messages.Single(message => message.Role == "tool").Content)!["error"]!;
            Assert.That(answer["expected"]!["name"]!.GetValue<string>(), Is.AnyOf(Names(item.Record.Tools)));
        });
    }

    private static string[] Names(JsonElement tools) =>
        [.. tools.EnumerateArray().Select(tool => tool.GetProperty("function").GetProperty("name").GetString()!)];

    [Test]
    public async Task AModelThatStopsBeforeTheItemFailsAndDidNotFollowNext()
    {
        var item = OceanCases().First(candidate => candidate.Record.Id == "produtos-preco-r50-json");
        var first = item.Record.Messages[2].Content;
        var harness = Create(true, index => [new(index == 0 ? first : "Não sei o preço.", 1, true)]);

        var result = await Run(harness, item);

        Assert.Multiple(() =>
        {
            Assert.That(result.Passed, Is.False);
            Assert.That(result.ToolCalls, Has.Count.EqualTo(1));
            Assert.That(result.ToolCalls[0].OfferedNext, Is.True);
            Assert.That(result.ToolCalls[0].Format, Is.EqualTo("json"));
            Assert.That(result.ToolCalls[0].Cut, Is.True);
        });
    }

    [Test]
    public async Task UnderV1TheSessionSendsV1MessagesAndOnlyAutomaticCasesRun()
    {
        var cases = ToolFormatEval.Select(OceanCases(), toolResultsV2: false, task: null, variant: null, limit: null);
        var item = cases.First(candidate => candidate.Record.Task == "contagem" && candidate.Record.Rows == 3);
        // The record speaks v2 (get_results); under v1 the model calls get_query_results, and the same question is scored.
        var answer = item.Record.Messages[^1].Content;
        var harness = Create(false, index => [new(index == 0 ? V1ResultsCall : answer, 1, true)]);

        var result = await Run(harness, item, toolResultsV2: false);

        Assert.Multiple(() =>
        {
            Assert.That(cases.Select(candidate => candidate.Record.Variant).Distinct(), Is.EqualTo(AutomaticOnly));
            Assert.That(harness.Model.Captured[1].Messages.Single(message => message.Role == "tool").Content, Does.StartWith("{\"status\":\"Succeeded\""));
            Assert.That(result.Format, Is.EqualTo("v1"));
            Assert.That(result.Passed, Is.True);
        });
    }

    [Test]
    public async Task AV2MetadataCallIsScoredAsTheCallTheModelMadeNotItsReads()
    {
        var item = OceanCases().First(candidate => candidate.Record.Task == "colecao-errada");
        var harness = Create(true, Replay(item.Record));

        var result = await Run(harness, item);

        Assert.Multiple(() =>
        {
            Assert.That(result.Passed, Is.True, result.Answer);
            Assert.That(result.ToolCalls.Select(call => call.Tool), Is.EqualTo(TwoFindFields));
            Assert.That(result.ToolCalls.Select(call => call.ErrorCode), Is.EqualTo(new[] { "UnknownCollection", null }));
            Assert.That(harness.Model.Captured[0].ToolsJson, Does.Contain("\"find_fields\"").And.Not.Contain("\"get_cached_schema\""));
        });
        var summary = ToolFormatEval.Summarize([result]);
        Assert.That((summary.ErrorRecoveriesAttempted, summary.ErrorRecoveries), Is.EqualTo((1, 1)));
    }

    [Test]
    public async Task AFollowedListNamesPageCountsAsNextFollowed()
    {
        var item = OceanCases().First(candidate => candidate.Record.Task == "colecoes-prefixo");
        var harness = Create(true, Replay(item.Record));

        var result = await Run(harness, item);

        Assert.That(result.ToolCalls.Select(call => (call.OfferedNext, call.FollowedNext)), Is.EqualTo(new (bool, bool?)[] { (true, null), (false, true) }));
    }

    [Test]
    public void UnderV1EveryExampleRunsOnceWithTheV1Catalog()
    {
        var cases = ToolFormatEval.Select(OceanCases(), toolResultsV2: false, task: null, variant: null, limit: null);

        Assert.Multiple(() =>
        {
            Assert.That(cases.Select(item => item.Record.Task), Does.Contain("colecao-errada").And.Contain("resumo-opcionais"));
            Assert.That(cases.Select(item => item.Record.Pair), Is.Unique);
        });
    }

    [Test]
    public async Task AValidateQueryCycleIsScoredAsTheTwoChecksTheModelMade()
    {
        var item = OceanCases().First(candidate => candidate.Record.Task == "validar-corrigir-campo");
        var harness = Create(true, Replay(item.Record));

        var result = await Run(harness, item);

        Assert.Multiple(() =>
        {
            Assert.That(result.Passed, Is.True, result.Answer);
            Assert.That(result.ToolCalls.Select(call => call.Tool), Is.EqualTo(TwoValidations));
            Assert.That(harness.Model.Captured[1].Messages.Single(message => message.Role == "tool").Content,
                Is.EqualTo(item.Record.Messages.First(message => message.Role == "tool").Content), "a avaliação manda a mensagem do dataset");
        });
    }

    [Test]
    public async Task AV2SummaryCallIsComposedOverTheCapturedPagesAndScored()
    {
        var item = OceanCases().First(candidate => candidate.Record.Task == "resumo-opcionais");
        var harness = Create(true, Replay(item.Record));

        var result = await Run(harness, item);

        Assert.Multiple(() =>
        {
            Assert.That(result.Passed, Is.True, result.Answer);
            Assert.That(result.ToolCalls.Select(call => call.Tool), Is.EqualTo(SummaryOnly));
            Assert.That(harness.Model.Captured[1].Messages.Single(message => message.Role == "tool").Content,
                Is.EqualTo(item.Record.Messages.Single(message => message.Role == "tool").Content), "a avaliação manda a mensagem do dataset");
            Assert.That(harness.Model.Captured[0].ToolsJson, Does.Contain("\"summarize_results\"").And.Not.Contain("\"get_query_results\""));
        });
    }

    [Test]
    public async Task ACaseCutByTheDeadlineIsATimeoutNotAnAnswer()
    {
        var item = OceanCases().First(candidate => candidate.Record.Id == "produtos-contagem-r3-json");
        var harness = Create(true, Replay(item.Record));
        harness.Model.BeforeStream = (index, token) => index == 0 ? Task.CompletedTask : Task.Delay(System.Threading.Timeout.Infinite, token);

        var result = await ToolFormatEval.RunCaseAsync(harness.Provider, harness.Settings, harness.Diagnostics, item, true,
            AgentModelProfiles.Ocean, seed: null, thinking: null, TimeSpan.FromMilliseconds(500), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorCode, Is.EqualTo(ToolFormatEval.TimeoutCode));
            Assert.That(result.Passed, Is.False);
            Assert.That(result.ToolCalls, Has.Count.EqualTo(1));
        });
    }

    [TestCase("number", "23.90", "O SKU-1025 custa R$ 23,90.", true)]
    [TestCase("number", "1234.5", "Total de 1.234,50 unidades.", true)]
    [TestCase("number", "14", "Vieram 14 documentos.", true)]
    [TestCase("number", "14", "Vieram 140 documentos.", false)]
    [TestCase("number", "3.67", "A média é 3.67.", true)]
    [TestCase("contains", "string", "lote é uma String.", true)]
    [TestCase("all", "P-0001,P-0004", "P-0001 e P-0004.", true)]
    [TestCase("all", "P-0001,P-0004", "Só o P-0001.", false)]
    [TestCase("any", "nenhum,não retornou", "Nenhum documento corresponde à consulta.", true)]
    [TestCase("any", "nenhum,não retornou", "O maior estoque é do SKU-1001.", false)]
    public void AnswersAreScoredAsTheDatasetDocuments(string match, string value, string answer, bool expected) =>
        Assert.That(ToolFormatEval.Matches(new(match, value), answer), Is.EqualTo(expected));

    [Test]
    public void TheSummaryComparesPairsAndCountsNextAndRecoveries()
    {
        static ToolFormatEvalCaseResult Result(string pair, string format, bool passed, params ToolFormatEvalCall[] calls) =>
            new($"{pair}-{format}", pair, "t", "automatic", format, "automatic", passed, passed, null, null, "", new("contains", "x"), calls, 0, 1, 10);
        var offered = new ToolFormatEvalCall(AgentProductToolNames.GetQueryResults, "{}", "Succeeded", null, "json", "selected", true, true, null);
        var followed = offered with { OfferedNext = false, FollowedNext = true };
        var failed = offered with { Status = "Failed", ErrorCode = "InvalidArguments", OfferedNext = false };

        var summary = ToolFormatEval.Summarize(
        [
            Result("a", "json", true, offered, followed), Result("a", "toon", true, offered),
            Result("b", "json", false, failed), Result("b", "toon", true, failed, offered),
        ]);

        Assert.Multiple(() =>
        {
            Assert.That((summary.Cases, summary.Passed, summary.PassRate), Is.EqualTo((4, 3, 0.75)));
            Assert.That(summary.Pairs, Is.EqualTo(new ToolFormatEvalPairs(2, 1, 0, 1, 0)));
            Assert.That((summary.NextOffered, summary.NextFollowed), Is.EqualTo((3, 1)));
            Assert.That((summary.ErrorRecoveriesAttempted, summary.ErrorRecoveries), Is.EqualTo((2, 1)));
            Assert.That(summary.ByFormat["toon"], Is.EqualTo(new ToolFormatEvalGroup(2, 2, 1)));
        });
    }

    [Test]
    public async Task RescoringJudgesTheSameAnswersWithTheCurrentExpectations()
    {
        var item = OceanCases().First(candidate => candidate.Record.Task == "tipo-vendidos");
        var stale = new ToolFormatDatasetExpected("contains", "Int64");
        var answer = "O campo vendidos é do tipo Long ($numberLong).";
        ToolFormatEvalCaseResult[] cases =
        [
            new(item.Record.Id, item.Record.Pair, item.Record.Task, item.Record.Variant, "v1", "automatic", false, false, null, null, answer,
                stale, [], 0, 1, 10),
            new("caso-que-saiu-do-dataset", "x", "x", "automatic", "v1", "automatic", true, true, null, null, "x", new("contains", "x"), [], 0, 1, 10),
            new(item.Record.Id + "-timeout", "x", "x", "automatic", "v1", "automatic", false, false, ToolFormatEval.TimeoutCode, null, answer,
                stale, [], 0, 1, 10),
        ];
        var report = new ToolFormatEvalReport(ToolFormatEval.ReportSchema, "pkg", "model", "local-agent-qwen3-v1", "ocean-fp16", null, null,
            "default", 7, "stale", ToolFormatEval.Summarize(cases), cases, "", "");
        var name = "tmp/rescore-" + Guid.NewGuid().ToString("N");
        var input = Path.Combine(RepositoryRoot, name + ".json");
        var output = Path.Combine(RepositoryRoot, name + "-out.json");
        Directory.CreateDirectory(Path.GetDirectoryName(input)!);
        try
        {
            await File.WriteAllTextAsync(input, JsonSerializer.Serialize(report, ToolFormatDatasetCommand.JsonOptions));

            Assert.That(await ToolFormatEvalCommand.RescoreAsync(name + ".json", null, name + "-out.json", RepositoryRoot), Is.EqualTo((int)ExitCode.Success));

            var rescored = JsonSerializer.Deserialize<ToolFormatEvalReport>(await File.ReadAllTextAsync(output), ToolFormatDatasetCommand.JsonOptions)!;
            Assert.Multiple(() =>
            {
                Assert.That(rescored.Cases[0].Passed, Is.True, "a resposta certa com outra redação passa com a expectativa atual");
                Assert.That(rescored.Cases[0].Expected, Is.EqualTo(item.Record.Expected));
                Assert.That(rescored.Cases[1].Passed, Is.True, "um caso que saiu do dataset mantém a pontuação");
                Assert.That(rescored.Cases[2].Passed, Is.False, "um turno com erro continua reprovado");
                Assert.That((rescored.Summary.Cases, rescored.Summary.Passed), Is.EqualTo((3, 2)));
            });
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }

    [Test]
    public void ThePackageContractIsFollowedUnlessPinned()
    {
        var model = Model();
        var v2 = model with { Metadata = model.Metadata! with { AgentContract = "local-agent-qwen3-v2" } };

        Assert.Multiple(() =>
        {
            Assert.That(ToolFormatEvalCommand.TryContract("package", model, out var packageV1) && !packageV1, Is.True);
            Assert.That(ToolFormatEvalCommand.TryContract("package", v2, out var packageV2) && packageV2, Is.True);
            Assert.That(ToolFormatEvalCommand.TryContract("v2", model, out var pinned) && pinned, Is.True);
            Assert.That(ToolFormatEvalCommand.TryContract("v3", model, out _), Is.False);
        });
    }

    [Test]
    public void AResumedRoundRunsOnlyTheCasesItHasNotMeasured()
    {
        var cases = ToolFormatEval.Select(OceanCases(), toolResultsV2: false, null, null, null, ToolFormatDataset.EvalSplit);
        ToolFormatEvalCaseResult Done(string id) => new(id, "", "", "automatic", "v1", "automatic", true, true, null, null, "", new("any", ""), [], 0, 1, 1);

        var pending = ToolFormatEval.Pending(cases, [Done(cases[0].Record.Id), Done(cases[2].Record.Id)]);

        Assert.Multiple(() =>
        {
            Assert.That(cases.Select(item => item.Record.Split).Distinct(), Is.EqualTo(new[] { ToolFormatDataset.EvalSplit }));
            Assert.That(pending.Select(item => item.Record.Id), Is.EqualTo(cases.Where((_, index) => index is not (0 or 2)).Select(item => item.Record.Id)));
            Assert.That(() => ToolFormatEval.Pending(cases, [Done("outro-dataset")]), Throws.InstanceOf<InvalidDataException>());
        });
    }

    [Test]
    public async Task TheCommandRefusesUnknownOptionsBeforeLoadingAnything()
    {
        Assert.That(await ToolFormatEvalCommand.RunAsync("missing", "ocean-fp16", "v9", null, null, null, null, null, null, null, "auto", false, false,
            null, null, false, null, RepositoryRoot), Is.EqualTo((int)ExitCode.Usage));
        Assert.That(await ToolFormatEvalCommand.RunAsync("missing", "nope", "package", null, null, null, null, null, null, null, "auto", false, false,
            null, null, false, null, RepositoryRoot), Is.EqualTo((int)ExitCode.Usage));
    }
}
