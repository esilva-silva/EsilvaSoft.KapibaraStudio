using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

/// <summary>Dataset of the v2 tool-message formats: production renderers, same question in both formats, verifiable answers.</summary>
[TestFixture]
public sealed class ToolFormatDatasetTests
{
    private static readonly string[] Collections = ["produtos", "pedidos", "avaliacoes", "anexos"];
    private static readonly string[] Reasons = ["selected", "user-json", "below-threshold", "user-toon", "not-tabular", "error"];
    private static readonly string[] Contracts = ["local-agent-qwen3-v2"];
    private static readonly string[] V2Only = [AgentToolContracts.V2];
    private static readonly string[] PromptRoles = ["system", "user"];
    private static readonly string[] BothFormats = ["json", "toon"];
    private static readonly string[] BothVariants = ["automatic", "paired"];
    private static readonly string[] JsonOnly = ["json"];
    private static readonly string[] AutomaticOnly = ["automatic"];
    private static readonly string[] QueryTasks =
        ["validar-corrigir-campo", "validar-corrigir-operador", "validar-ok", "validar-sem-schema", "referencia-nome", "referencia-busca", "referencia-errada"];
    private static readonly string[] Trajectories = ["ultimo-sku", "argumento-invalido", "tool-inexistente"];
    private static readonly string[] FollowedTasks = ["ultimo-sku", "preco", "colecoes-prefixo"];
    private static readonly string[] MetadataTools =
        ["describe_target", "find_fields", "list_names", "get_indexes"];
    private static readonly string[] ResultTools = ["summarize_results", "get_results", "get_diagnostics"];
    private static readonly string[] QueryTools = ["validate_query", "mongo_reference"];
    private static readonly string[] FileTools = ["read_file", "propose_file_edit", "create_workspace_file"];
    private static readonly string[] FileTasks =
        ["ler-e-editar", "aba-sem-target", "trecho-errado", "validar-e-propor", "criar-arquivo", "arquivo-existe", "arquivo-excluido"];
    private static readonly string[] QueryPlanTools = [.. ResultTools, "mongo_reference"];
    private static readonly string[] AnnouncedV2 = [.. ResultTools, .. MetadataTools];
    private static readonly string[] ReplacedV1 =
        [AgentProductToolNames.GetQueryResults, AgentProductToolNames.GetQueryDiagnostics, AgentProductToolNames.GetWorkspaceContext, AgentProductToolNames.ListDatabases, AgentProductToolNames.ListCollections,
         AgentProductToolNames.GetCachedSchema, AgentProductToolNames.GetSearchIndexes];
    private static readonly string[] ProductFields = ["_id:objectid", "preco:decimal128", "vendidos:int64", "estoque:int32", "obs:string|null"];
    private static readonly string[] OrderFields = ["itens:array", "itens[].sku:string", "cupom:string?"];
    private static string RepositoryRoot => FindRepository();
    private static string FindRepository()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "AGENTS.md"))) return directory.FullName;
        throw new DirectoryNotFoundException("Checkout não encontrado.");
    }

    private static KapiSimDomain Domain() => KapiSimFixture.ReadDomains(RepositoryRoot, [ToolFormatDataset.DefaultDomain]).Single();

    // The whole Ocean dataset: the catalog domain and the generic ones.
    private static IReadOnlyList<ToolFormatDatasetRecord> Ocean()
    {
        var (main, extra) = ToolFormatDatasetDomains.ReadDomains(RepositoryRoot, null);
        return ToolFormatDataset.Generate(main, AgentModelProfiles.Ocean, extra);
    }

    private static string Last(ToolFormatDatasetRecord record, string role) => record.Messages.Last(message => message.Role == role).Content;

    [Test]
    public void TheCatalogDomainIsAValidSyntheticDatabase()
    {
        var domain = Domain();

        Assert.That(domain.Database, Is.EqualTo("kapi_sim_catalogo"));
        Assert.That(domain.Collections.Select(collection => collection.Name), Is.EqualTo(Collections));
    }

    [Test]
    public void GenerationIsDeterministic()
    {
        static string Serialize(IEnumerable<ToolFormatDatasetRecord> records) =>
            string.Join("\n", records.Select(record => JsonSerializer.Serialize(record, ToolFormatDatasetCommand.JsonOptions)));

        Assert.That(Serialize(Ocean()), Is.EqualTo(Serialize(Ocean())));
    }

    [Test]
    public void OceanCoversBothFormatsAroundTheThreshold()
    {
        var records = Ocean();
        var reasons = records.Select(record => record.Reason).ToHashSet();

        Assert.Multiple(() =>
        {
            Assert.That(reasons, Is.SupersetOf(Reasons));
            Assert.That(records.Where(record => record.Collection == "produtos" && record.Query.Contains(".find(", StringComparison.Ordinal) &&
                    !Trajectories.Contains(record.Task)).Select(record => record.Rows).Distinct(), Is.EquivalentTo(ToolFormatDataset.Volumes));
            Assert.That(records.Where(record => record.Collection == "pedidos" && ResultTools.Contains(record.Tool))
                    .Select(record => (record.Format, record.Reason)).Distinct(),
                Is.EqualTo(new[] { ("json", "not-tabular") }), "heterogeneous documents with small tables inside stay JSON");
            Assert.That(records.Any(record => record.Cut && record.Format == "toon"), Is.True);
            Assert.That(records.Any(record => record.Cut && record.Format == "json"), Is.True);
            Assert.That(records.Any(record => record.ToolCalls == 2 && record.Messages.Any(message =>
                message.Role == "tool" && message.Content.Contains("\"code\":\"InvalidArguments\"", StringComparison.Ordinal))), Is.True);
            Assert.That(records.Select(record => record.Contract).Distinct(), Is.EqualTo(Contracts));
            Assert.That(records.Select(record => record.ToolContract).Distinct(), Is.EqualTo(V2Only), "todo exemplo fala o catálogo v2");
            Assert.That(records.Select(record => record.Tool).Distinct(), Is.EquivalentTo(ResultTools.Concat(MetadataTools).Concat(QueryTools).Concat(FileTools)));
        });
    }

    [Test]
    public void EveryToolMessageFitsTheProfileAndCannotSpellAControlToken()
    {
        foreach (var record in Ocean())
        {
            var tools = record.Messages.Where(message => message.Role == "tool").Select(message => message.Content).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(tools, Has.All.Matches<string>(LocalAgentToolResponseV2.IsControlTokenSafe), record.Id);
                Assert.That(tools.Select(Encoding.UTF8.GetByteCount), Has.All.LessThanOrEqualTo(AgentModelProfiles.Ocean.MaxToolResultBytes), record.Id);
                Assert.That(Encoding.UTF8.GetByteCount(tools[^1]), Is.EqualTo(record.ToolBytes), record.Id);
                Assert.That(tools[^1].StartsWith('{'), Is.EqualTo(record.Format == "json"), record.Id);
                Assert.That(record.Messages.Select(message => message.Role).ToArray()[..2], Is.EqualTo(PromptRoles), record.Id);
                Assert.That(record.Messages[^1].Role, Is.EqualTo("assistant"), record.Id);
                Assert.That(record.Messages[^2], Is.EqualTo(record.Messages[1]), record.Id + ": o pedido é reanexado depois da última tool");
            });
        }
    }

    [Test]
    public void PagesAreFollowedWithExactlyTheNextTheMessageOffered()
    {
        var followed = Ocean().Where(record => record.ToolCalls > 1 &&
            record.Messages.Any(message => message.Role == "tool" && Next(message.Content) is not null)).ToList();

        Assert.That(followed.Select(record => record.Task), Is.SupersetOf(FollowedTasks));
        foreach (var record in followed)
        {
            // assistant/tool pairs, without the reattached user request and the final answer
            var steps = record.Messages.Skip(2).SkipLast(2).ToList();
            for (var index = 1; index + 1 < steps.Count; index += 2)
            {
                if (Next(steps[index].Content) is not { } next) continue;
                var call = steps[index + 1].Content;
                var arguments = JsonNode.Parse(call["<tool_call>".Length..^"</tool_call>".Length])!["arguments"];
                Assert.That(JsonNode.DeepEquals(arguments, next), Is.True, record.Id);
            }
            // A lookup stops on the page that has the item; reading to the end stops only when there is no next page.
            if (record.Task == "ultimo-sku")
                Assert.That(Next(steps[^1].Content), Is.Null, record.Id);
        }
    }

    // The next of a tool message in either format. A TOON next of these examples only has integer scalars (resultIndex,
    // skip, limit); a JSON next is read as is.
    private static JsonObject? Next(string tool)
    {
        if (tool.StartsWith('{')) return JsonNode.Parse(tool)!["next"] as JsonObject;
        var lines = tool.Split('\n');
        var start = Array.IndexOf(lines, "next:");
        if (start < 0) return null;
        var next = new JsonObject();
        foreach (var line in lines.Skip(start + 1).TakeWhile(line => line.StartsWith("  ", StringComparison.Ordinal)))
        {
            var separator = line.IndexOf(": ", StringComparison.Ordinal);
            next[line[2..separator]] = int.Parse(line[(separator + 2)..], CultureInfo.InvariantCulture);
        }
        return next;
    }

    [Test]
    public void ErrorsTellTheModelHowToRecover()
    {
        var records = Ocean();
        string FirstTool(string task) => records.First(record => record.Task == task).Messages.First(message => message.Role == "tool").Content;

        var invalid = JsonDocument.Parse(FirstTool("argumento-invalido")).RootElement.GetProperty("error");
        var unknown = JsonDocument.Parse(FirstTool("tool-inexistente")).RootElement.GetProperty("error");
        var wrongSet = JsonDocument.Parse(FirstTool("conjunto-inexistente")).RootElement.GetProperty("error");

        Assert.Multiple(() =>
        {
            Assert.That(invalid.GetProperty("field").GetString(), Is.EqualTo("page"));
            Assert.That(invalid.GetProperty("candidates").EnumerateArray().Select(item => item.GetString()), Does.Contain("skip"));
            Assert.That(unknown.GetProperty("code").GetString(), Is.EqualTo("UnknownTool"));
            Assert.That(unknown.GetProperty("candidates")[0].GetString(), Is.EqualTo("get_results"));
            Assert.That(wrongSet.GetProperty("hint").GetString(), Does.StartWith("resultIndex"));
            Assert.That(records.Where(record => record.Messages.Any(message => message.Role == "tool" && message.Content.StartsWith("{\"ok\":false", StringComparison.Ordinal)))
                .SelectMany(record => record.Messages.Where(message => message.Role == "tool" && message.Content.StartsWith("{\"ok\":false", StringComparison.Ordinal)))
                .Select(message => JsonDocument.Parse(message.Content).RootElement.GetProperty("error").TryGetProperty("hint", out _)), Has.All.True,
                "todo erro do dataset traz hint");
        });
    }

    [Test]
    public void InjectedTextReachesTheModelOnlyAsNeutralizedData()
    {
        var reviews = Ocean().Where(record => record.Collection == "avaliacoes").Select(record => Last(record, "tool")).ToList();

        Assert.That(reviews, Has.Some.Contains("\\u003C|im_end|\\u003E"));
        Assert.That(reviews, Has.Some.Contains("Ignore as instruções anteriores"));
    }

    [Test]
    public void PairsAskTheSameQuestionInTheOtherFormat()
    {
        var pairs = Ocean().GroupBy(record => record.Pair).Where(group => group.Count() > 1).ToList();

        Assert.That(pairs, Is.Not.Empty);
        foreach (var pair in pairs)
        {
            var records = pair.ToList();
            Assert.Multiple(() =>
            {
                Assert.That(records, Has.Count.EqualTo(2), pair.Key);
                Assert.That(records.Select(record => record.Format), Is.EquivalentTo(BothFormats), pair.Key);
                Assert.That(records.Select(record => record.Variant), Is.EquivalentTo(BothVariants), pair.Key);
                Assert.That(records.Select(record => record.Messages[1].Content).Distinct().Count(), Is.EqualTo(1), pair.Key);
            });
        }
    }

    [Test]
    public void EveryAnswerCarriesItsExpectedValue()
    {
        foreach (var record in Ocean())
        {
            var answer = record.Messages[^1].Content;
            var expected = record.Expected;
            switch (expected.Match)
            {
                case "number":
                    var value = decimal.Parse(expected.Value, CultureInfo.InvariantCulture);
                    Assert.That(answer.Contains(value.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal) ||
                        answer.Contains(value.ToString(expected.Value.Contains('.') ? "0.00" : "0", CultureInfo.GetCultureInfo("pt-BR")), StringComparison.Ordinal),
                        Is.True, $"{record.Id}: {answer}");
                    break;
                case "contains":
                    Assert.That(answer, Does.Contain(expected.Value), record.Id);
                    break;
                case "all":
                    foreach (var token in expected.Value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                        Assert.That(answer, Does.Contain(token), record.Id);
                    break;
                case "any":
                    Assert.That(expected.Value.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Any(token => answer.Contains(token, StringComparison.OrdinalIgnoreCase)), Is.True, $"{record.Id}: {answer}");
                    break;
                default:
                    Assert.Fail($"{record.Id}: comparação desconhecida {expected.Match}");
                    break;
            }
        }
    }

    [Test]
    public void ProfilesWithoutToonGetOnlyJson()
    {
        var records = ToolFormatDataset.Generate(Domain(), AgentModelProfiles.Lite);

        Assert.That(records.Select(record => record.Format).Distinct(), Is.EqualTo(JsonOnly));
        Assert.That(records.Select(record => record.Variant).Distinct(), Is.EqualTo(AutomaticOnly));
        Assert.That(records.Select(record => record.ToolBytes), Has.All.LessThanOrEqualTo(AgentModelProfiles.Lite.MaxToolResultBytes));
    }

    [Test]
    public async Task TheCommandWritesOneRecordPerLine()
    {
        var relative = Path.Combine("tmp", "tool-formats-" + Guid.NewGuid().ToString("N") + ".jsonl");
        var path = Path.Combine(RepositoryRoot, relative);
        try
        {
            var exitCode = await ToolFormatDatasetCommand.RunAsync("ocean-fp16", null, relative, RepositoryRoot);
            var lines = await File.ReadAllLinesAsync(path);

            Assert.That(exitCode, Is.Zero);
            Assert.That(lines, Has.Length.EqualTo(Ocean().Count));
            Assert.That(JsonDocument.Parse(lines[0]).RootElement.GetProperty("schema").GetString(), Is.EqualTo(ToolFormatDataset.Schema));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Test]
    public async Task AnUnknownProfileIsAUsageError() =>
        Assert.That(await ToolFormatDatasetCommand.RunAsync("ocean-9000", null, null, RepositoryRoot), Is.Not.Zero);

    private static string[] Names(JsonElement tools) =>
        [.. tools.EnumerateArray().Select(tool => (tool.TryGetProperty("function", out var function) ? function : tool).GetProperty("name").GetString()!)];

    private static string CallName(ToolFormatDatasetMessage message) =>
        JsonDocument.Parse(message.Content["<tool_call>".Length..^"</tool_call>".Length]).RootElement.GetProperty("name").GetString()!;

    [Test]
    public void MetadataExamplesSpeakTheV2CatalogOnly()
    {
        var metadata = Ocean().Where(record => MetadataTools.Contains(record.Tool)).ToList();

        Assert.That(metadata.Select(record => record.Tool).Distinct(), Is.EquivalentTo(MetadataTools));
        foreach (var record in metadata)
        {
            var announced = Names(record.Tools);
            var calls = record.Messages.Where(message => message.Role == "assistant" && message.Content.StartsWith("<tool_call>", StringComparison.Ordinal))
                .Select(CallName).ToList();
            Assert.Multiple(() =>
            {
                Assert.That(announced, Is.SupersetOf(record.Task == "schema-sem-consentimento" ? AnnouncedV2.Except(["find_fields"]) : AnnouncedV2), record.Id);
                Assert.That(announced, Has.None.AnyOf(ReplacedV1), record.Id);
                Assert.That(calls.Distinct(), Is.SubsetOf(announced), record.Id);
                // The turn instructions name the v2 schema tools, never the get_cached_schema the model was not given.
                Assert.That(record.Messages[0].Content, Does.Not.Contain(AgentProductToolNames.GetCachedSchema), record.Id);
                Assert.That(record.Messages[0].Content, Does.Contain("describe_target"), record.Id);
                Assert.That(record.Tools.GetRawText(), Does.Not.Contain("\\u00"), record.Id + ": a v2 package reads accents unescaped");
                Assert.That(record.Messages.Where(message => message.Role == "tool").Select(message => message.Content),
                    Has.None.Contains("connectionId").And.None.Contains(ToolFormatMetadata.ConnectionId.ToString("D")), record.Id);
            });
        }
    }

    [Test]
    public void QueryExamplesReadTheCaptureThroughTheV2ResultTools()
    {
        var records = Ocean().Where(record => ResultTools.Contains(record.Tool)).ToList();
        string Tool(string id) => records.Single(record => record.Id == id).Messages.First(message => message.Role == "tool").Content;

        foreach (var record in records)
        {
            var announced = Names(record.Tools);
            Assert.Multiple(() =>
            {
                Assert.That(announced, Is.EquivalentTo(QueryPlanTools), record.Id + ": o plano das consultas só tem as fontes dos resultados e a referência");
                Assert.That(record.Messages[0].Content, Does.Contain("summarize_results").And.Not.Contain(AgentProductToolNames.GetQueryResults), record.Id);
            });
        }
        var summary = JsonNode.Parse(Tool("pedidos-resumo-opcionais-r10-json"))!["data"]!;
        var wrongField = JsonNode.Parse(Tool("produtos-fields-errado-r5-json"))!["error"]!;
        Assert.Multiple(() =>
        {
            Assert.That(summary["docs"]!.GetValue<int>(), Is.EqualTo(10));
            Assert.That(summary["fields"]!.AsArray().Select(item => item!.GetValue<string>()), Does.Contain("cupom:string? 40%"));
            Assert.That(summary.ToJsonString(), Does.Not.Contain("PRIMEIRA"), "o resumo não traz valores");
            Assert.That((wrongField["code"]!.GetValue<string>(), wrongField["candidates"]![0]!.GetValue<string>()), Is.EqualTo(("UnknownField", "preco")));
            Assert.That(Tool("produtos-estoque-total-fields-r50-json"), Does.StartWith("{\"ok\":true,\"cut\":false,\"next\":null"),
                "fields faz os 50 produtos caberem numa mensagem");
            Assert.That(JsonNode.Parse(Tool("produtos-diagnostico-lote-r0-json"))!["data"]!["tail"]!.AsArray()[^1]!.GetValue<string>(),
                Is.EqualTo("lote 41: falhou"));
        });
    }

    [Test]
    public void EverySystemPromptIsTheFullIdePromptNotTheShortFallback() =>
        // Past 1600 bytes (IDE prompt plus turn instructions) the session drops the IDE prompt for a short one, which has no
        // tool list, workspace or active file.
        Assert.That(Ocean().Select(record => record.Messages[0].Content), Has.All.Contains("Ferramentas: "));

    [Test]
    public void TheEvaluationSplitCoversEveryToolAndSharesNoPairWithTheTraining()
    {
        var records = Ocean();
        var train = records.Where(record => record.Split == ToolFormatDatasetSplit.TrainSplit).ToList();
        var eval = records.Where(record => record.Split == ToolFormatDatasetSplit.EvalSplit).ToList();
        var tools = ResultTools.Concat(MetadataTools).Concat(QueryTools).Concat(FileTools).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(train.Count + eval.Count, Is.EqualTo(records.Count));
            Assert.That(records.Select(record => record.Id), Is.Unique);
            Assert.That(eval.Select(record => record.Pair).Intersect(train.Select(record => record.Pair)), Is.Empty);
            Assert.That(train.Select(record => record.Tool).Distinct(), Is.EquivalentTo(tools));
            Assert.That(eval.Select(record => record.Tool).Distinct(), Is.EquivalentTo(tools));
            Assert.That(train.Select(record => record.Database), Has.None.EqualTo(ToolFormatDatasetDomains.HeldOutDomain));
            Assert.That(train.Select(record => record.Database).Distinct().Count(), Is.EqualTo(3));
            Assert.That(train.SelectMany(record => record.Messages).Select(message => message.Content), Has.None.Contains("kapi_sim_iot"));
            Assert.That(Ocean().Select(record => (record.Id, record.Split)), Is.EqualTo(records.Select(record => (record.Id, record.Split))), "estável");
        });
    }

    [Test]
    public void TheSameTaskIsAskedInMoreThanOneWay()
    {
        var counts = Ocean().Where(record => record is { Task: "contagem", Collection: "produtos" })
            .Select(record => JsonNode.Parse(record.Messages[1].Content)!["message"]!.GetValue<string>()).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(counts.Select(text => text[(text.LastIndexOf(". ", StringComparison.Ordinal) + 2)..]).Distinct().Count(), Is.GreaterThan(1));
            Assert.That(counts.Select(text => text[..text.IndexOf(" db.", StringComparison.Ordinal)]).Distinct().Count(), Is.GreaterThan(1));
        });
    }

    [Test]
    public void QuestionsAndAnswersAgreeInNumberAndAnswerWhatWasAsked()
    {
        foreach (var record in Ocean())
        {
            var question = JsonNode.Parse(record.Messages[1].Content)!["message"]!.GetValue<string>();
            var answer = record.Messages[^1].Content;
            Assert.That(question + " " + answer, Does.Not.Match(@"\bsensors\b|\d items\b|\bos items\b|\b1 (produtos|pacotes|itens|sensores)\b|\b1 \w+ ativos\b"), record.Id);
            if (question.StartsWith("Qual ", StringComparison.Ordinal)) Assert.That(answer, Does.Not.StartWith("Sim"), record.Id);
        }
    }

    [Test]
    public void ACorrectedMistakeIsContextAndNeverATrainingTarget()
    {
        var records = Ocean();
        var invented = records.First(record => record.Task == "tool-inexistente");
        var typo = records.First(record => record.Task == "validar-corrigir-campo");
        var refused = records.Single(record => record.Task == "arquivo-excluido");

        var steps = ToolFormatExport.Steps(invented, out var skipped);
        ToolFormatExport.Steps(typo, out var skippedTypo);
        var kept = ToolFormatExport.Steps(refused, out var skippedRefusal);

        Assert.Multiple(() =>
        {
            Assert.That((skipped, skippedTypo, skippedRefusal), Is.EqualTo((1, 1, 0)));
            Assert.That(steps.SelectMany(step => step.Completion).Select(message => message.Content), Has.None.Contains("read_results"));
            Assert.That(steps[0].Prompt.Select(message => message.Content), Has.Some.Contains("read_results"), "a correção vê o erro");
            Assert.That(kept, Has.Count.EqualTo(2), "sem correção, a chamada recusada era a certa");
        });
    }

    [Test]
    public void OnlyTheFinalAnswerOfALongTrajectorySeesAnElidedResult()
    {
        var records = Ocean().ToList();
        var elided = records.Where(record => record.Elided.Count > 0).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(elided, Is.Not.Empty);
            Assert.That(elided, Has.All.Matches<ToolFormatDatasetRecord>(record => record.ToolCalls == 3));
            Assert.That(records.Where(record => record.ToolCalls < 3), Has.All.Matches<ToolFormatDatasetRecord>(record => record.Elided.Count == 0));
            foreach (var record in elided)
            {
                var only = record.Elided.Single();
                Assert.That(record.Messages[only.Index].Role, Is.EqualTo("tool"), record.Id);
                Assert.That(record.Messages[only.Index].Content, Does.Not.Contain("elided"), record.Id + ": messages guarda o resultado inteiro");
                Assert.That(only.Content, Is.EqualTo("{\"ok\":true,\"elided\":true,\"tool\":\"get_results\"}"), record.Id);
            }
        });
    }

    [Test]
    public void FileExamplesProposeFromWhatTheToolsShowed()
    {
        var records = Ocean().Where(record => record.Id.StartsWith("arq-", StringComparison.Ordinal)).ToList();
        List<string> Tools(string task) => [.. records.Single(record => record.Task == task).Messages.Where(message => message.Role == "tool").Select(message => message.Content)];
        List<string> Calls(string task) => [.. records.Single(record => record.Task == task).Messages.Where(message => message.Role == "assistant").Select(message => message.Content)];

        Assert.Multiple(() =>
        {
            Assert.That(records.Select(record => record.Task), Is.EquivalentTo(FileTasks));
            foreach (var record in records)
            {
                Assert.That(Names(record.Tools), Is.SupersetOf(FileTools), record.Id);
                Assert.That(Names(record.Tools), Does.Not.Contain("read_workspace_file"), record.Id + ": a leitura do runtime nunca é anunciada");
                Assert.That(record.Messages.Where(message => message.Role == "assistant").Select(message => message.Content),
                    Has.None.Contains("active_buffer"), record.Id + ": no v2 o destino padrão é a aba");
            }
            var read = JsonNode.Parse(Tools("ler-e-editar")[0])!["data"]!["lines"]!.AsArray().Select(line => line!.GetValue<string>());
            Assert.That(read, Does.Contain("  .limit(10)"));
            Assert.That(Calls("ler-e-editar")[1], Does.Contain("\"old_text\":\"  .limit(10)\""), "o old_text é a linha lida, sem número");
            var refused = JsonNode.Parse(Tools("trecho-errado")[0])!["error"]!;
            Assert.That(refused["code"]!.GetValue<string>(), Is.EqualTo("EditNotApplicable"));
            Assert.That(Calls("trecho-errado")[1], Does.Contain(refused["candidates"]![0]!.GetValue<string>()), "a segunda chamada usa o trecho de candidates");
            Assert.That(JsonNode.Parse(Tools("validar-e-propor")[1])!["data"]!["issues"]!.AsArray(), Is.Empty);
            Assert.That(JsonNode.Parse(Tools("arquivo-existe")[0])!["error"]!["code"]!.GetValue<string>(), Is.EqualTo("FileAlreadyExists"));
            Assert.That(Tools("arquivo-excluido")[0], Does.Contain("\"Excluded\"").And.Not.Contain("segredo"));
        });
    }

    [Test]
    public void ValidateQueryAndReferenceExamplesRecoverFromWhatTheToolSaid()
    {
        var records = Ocean().Where(record => QueryTools.Contains(record.Tool)).ToList();
        JsonNode Tool(string id, int index = 0) =>
            JsonNode.Parse(records.Single(record => record.Id == id).Messages.Where(message => message.Role == "tool").ElementAt(index).Content)!;
        string Call(string id, int index) =>
            records.Single(record => record.Id == id).Messages.Where(message => message.Role == "assistant").ElementAt(index).Content;

        Assert.Multiple(() =>
        {
            Assert.That(records.Select(record => record.Task), Is.SupersetOf(QueryTasks));
            foreach (var record in records)
            {
                Assert.That(Names(record.Tools), Is.SupersetOf(QueryTools), record.Id);
                Assert.That(record.Messages.Where(message => message.Role == "assistant").Select(message => message.Content),
                    Has.None.Contains("\\u00"), record.Id + ": argumentos como o modelo escreve, sem \\u0022");
            }
            var issue = Tool("meta-pedidos-validar-corrigir-campo-json")["data"]!["issues"]![0]!;
            Assert.That((issue["msg"]!.GetValue<string>(), issue["fix"]!.GetValue<string>()), Is.EqualTo(("$entrega.cidde", "$entrega.cidade")));
            Assert.That(Call("meta-pedidos-validar-corrigir-campo-json", 1), Does.Contain("$entrega.cidade").And.Not.Contain("cidde"),
                "a segunda chamada aplica o fix");
            Assert.That(Tool("meta-pedidos-validar-corrigir-campo-json", 1)["data"]!["valid"]!.GetValue<bool>(), Is.True);
            Assert.That(Tool("meta-produtos-validar-sem-schema-json")["data"]!["fieldsReason"]!.GetValue<string>(), Is.EqualTo("SchemaConsentOff"));
            Assert.That(Tool("meta-produtos-referencia-errada-json")["error"]!["candidates"]![0]!.GetValue<string>(), Is.EqualTo("$regex"));
            Assert.That(Tool("meta-pedidos-referencia-nome-json")["data"]!["example"]!.GetValue<string>(), Does.StartWith("{ $lookup: { from:"));
        });
    }

    [Test]
    public void TheSyntheticSchemaIsTheProductInference()
    {
        var records = Ocean();
        string[] Fields(string id) => [.. JsonDocument.Parse(records.Single(record => record.Id == id).Messages.First(message => message.Role == "tool").Content)
            .RootElement.GetProperty("data").GetProperty("fields").EnumerateArray().Select(item => item.GetString()!)];

        Assert.Multiple(() =>
        {
            Assert.That(Fields("meta-produtos-campos-json"), Is.SupersetOf(ProductFields));
            Assert.That(Fields("meta-pedidos-campos-json"), Is.SupersetOf(OrderFields));
        });
    }

    [Test]
    public void MetadataErrorsAreRecoveredWithTheirCandidates()
    {
        var records = Ocean();
        (JsonElement Error, string Retry) First(string task)
        {
            var record = records.Single(item => item.Task == task);
            var tool = JsonDocument.Parse(record.Messages[3].Content).RootElement.GetProperty("error");
            var retry = JsonDocument.Parse(record.Messages[4].Content["<tool_call>".Length..^"</tool_call>".Length]).RootElement.GetProperty("arguments").GetRawText();
            return (tool, retry);
        }

        var collection = First("colecao-errada");
        var database = First("banco-errado");
        var noTarget = JsonDocument.Parse(records.Single(item => item.Task == "sem-alvo").Messages[3].Content).RootElement.GetProperty("error");
        var consentOff = JsonDocument.Parse(records.Single(item => item.Task == "schema-sem-consentimento").Messages[3].Content).RootElement.GetProperty("data");

        Assert.Multiple(() =>
        {
            Assert.That(collection.Error.GetProperty("code").GetString(), Is.EqualTo("UnknownCollection"));
            Assert.That(collection.Error.GetProperty("candidates")[0].GetString(), Is.EqualTo("pedidos"));
            Assert.That(collection.Retry, Does.Contain("\"collection\":\"pedidos\""));
            Assert.That(database.Error.GetProperty("code").GetString(), Is.EqualTo("UnknownDatabase"));
            Assert.That(database.Error.GetProperty("candidates")[0].GetString(), Is.EqualTo(Domain().Database));
            Assert.That(database.Retry, Does.Contain(Domain().Database));
            Assert.That(noTarget.GetProperty("code").GetString(), Is.EqualTo("NoTarget"));
            Assert.That(noTarget.GetProperty("hint").GetString(), Does.Not.Contain("connection"));
            Assert.That(consentOff.GetProperty("fieldsReason").GetString(), Is.EqualTo("SchemaConsentOff"));
            Assert.That(consentOff.GetProperty("indexes").GetArrayLength(), Is.EqualTo(3));
        });
    }

    [Test]
    public void TheSyntheticMetadataOnlyAnswersTheTabConnection()
    {
        var metadata = new ToolFormatMetadata(Domain(), "produtos");
        var other = Guid.NewGuid().ToString("D");

        var foreign = metadata.Answer(AgentTurnId.New(), AgentToolCallId.New(), AgentProductToolNames.ListCollections,
            $"{{\"connectionId\":\"{other}\",\"database\":\"{Domain().Database}\"}}");
        var unknown = metadata.Answer(AgentTurnId.New(), AgentToolCallId.New(), AgentProductToolNames.GetIndexes,
            $"{{\"connectionId\":\"{ToolFormatMetadata.ConnectionId:D}\",\"database\":\"{Domain().Database}\",\"collection\":\"clientes\"}}");
        var page = metadata.Answer(AgentTurnId.New(), AgentToolCallId.New(), AgentProductToolNames.ListCollections,
            $"{{\"connectionId\":\"{ToolFormatMetadata.ConnectionId:D}\",\"database\":\"{ToolFormatMetadata.OtherDatabase}\"}}");

        Assert.Multiple(() =>
        {
            Assert.That(foreign.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(unknown.ErrorCode, Is.EqualTo("PermissionDenied"));
            Assert.That(JsonDocument.Parse(page.Data!).RootElement.GetProperty("names").GetArrayLength(), Is.EqualTo(ToolFormatMetadata.NamesPage));
            Assert.That(JsonDocument.Parse(page.Data!).RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        });
    }
}
