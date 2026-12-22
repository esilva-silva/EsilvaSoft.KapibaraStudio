using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Package 3 of kapibara-tools-v2: get_results, summarize_results and get_diagnostics, composed in the local session over
/// reads of get_query_results and get_query_diagnostics (docs/MVP/contratos/tools-agentes-v2.md).
/// </summary>
[TestFixture]
public sealed class LocalAgentToolsV2ResultsTests
{
    private static readonly string[] Plan = [GetQueryResults, GetQueryDiagnostics];
    private static readonly string[] OneRead = [GetQueryResults];
    private static readonly string[] TwoPages = ["""{"resultIndex":0,"skip":0,"limit":100}""", """{"resultIndex":0,"skip":2,"limit":100}"""];
    private static readonly string[] ResultTools = [AgentToolCatalogV2.GetResults, AgentToolCatalogV2.SummarizeResults, AgentToolCatalogV2.GetDiagnostics];
    private static readonly string[] ProjectedPaths = ["_id", "total.$numberDecimal", "itens.qtd"];

    private static readonly string[] Orders =
    [
        """{"_id":{"$oid":"6650a0000000000000000001"},"status":"pago","total":{"$numberDecimal":"10.50"},"cupom":"PRIMEIRA10","cliente":{"nome":"Ana","email":"ana@example.com"},"itens":[{"sku":"S-1","qtd":{"$numberInt":"1"}},{"sku":"S-2","qtd":{"$numberInt":"2"}}]}""",
        """{"_id":{"$oid":"6650a0000000000000000002"},"status":"novo","total":{"$numberDouble":"7.5"},"cliente":{"nome":"Bia","email":"bia@example.com"},"itens":[{"sku":"S-3","qtd":{"$numberInt":"1"}}]}""",
        """{"_id":{"$oid":"6650a0000000000000000003"},"status":"pago","total":{"$numberDecimal":"3.00"},"cliente":{"nome":"Caio","email":"caio@example.com"},"itens":[]}""",
    ];

    private static LocalAgentToolV2Scope Scope(string[]? plan = null, int maximumBytes = 6144) =>
        new(Guid.NewGuid(), "loja", "pedidos", (plan ?? Plan).ToHashSet(StringComparer.Ordinal), false, maximumBytes);

    private static string Page(IEnumerable<string> documents, bool hasMore = false, int sets = 1, bool available = true, bool truncated = false) =>
        JsonSerializer.Serialize(new
        {
            available, executionId = Guid.Empty.ToString("D"), tabId = "tab", resultIndex = 0, resultSetCount = sets,
            results = documents, hasMore, truncated, sourceTruncated = false,
        });

    private static string Diagnostics(string messages, string errors = "", string status = "Failed", string? code = "E11000", bool available = true) =>
        JsonSerializer.Serialize(new
        {
            available, executionId = Guid.Empty.ToString("D"), tabId = "tab", status, errorCode = code, messages, errors,
            durationMs = 12, truncated = false,
        });

    // The v1 handler over Orders: the page asked for, with hasMore past it.
    private static string Results(LocalAgentV1Read read)
    {
        var arguments = JsonNode.Parse(read.ArgumentsJson)!;
        var skip = arguments["skip"]!.GetValue<int>();
        var limit = arguments["limit"]!.GetValue<int>();
        return Page(Orders.Skip(skip).Take(limit), skip + limit < Orders.Length);
    }

    private static (LocalAgentToolV2Outcome Outcome, List<LocalAgentV1Read> Reads) Drive(string tool, string arguments,
        LocalAgentToolV2Scope? scope = null, Func<LocalAgentV1Read, string?>? answer = null, Func<LocalAgentV1Read, string?>? error = null)
    {
        var run = LocalAgentToolV2Run.Start(tool, arguments, scope ?? Scope());
        var reads = new List<LocalAgentV1Read>();
        foreach (var read in run.Reads)
        {
            reads.Add(read);
            var code = error?.Invoke(read);
            run.Last = new AgentToolResult(AgentSessionId.New(), AgentTurnId.New(), AgentToolCallId.New(),
                code is null ? AgentToolResultStatus.Succeeded : AgentToolResultStatus.Failed, code is null ? (answer ?? Results)(read) : null, code);
        }
        return (run.Outcome!, reads);
    }

    private static void AssertData(LocalAgentToolV2Outcome outcome, string expected) =>
        Assert.That(JsonNode.DeepEquals(outcome.Data, JsonNode.Parse(expected)), Is.True, outcome.Data?.ToJsonString() ?? outcome.ErrorCode);

    private static int Bytes(LocalAgentToolV2Outcome outcome) => LocalAgentToolResponseV2.MessageBytes(outcome.Data!, outcome.Cut, outcome.Next);

    [Test]
    public void GetResultsReadsOnePageAndSendsTheDocumentsAsObjects()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.GetResults, "{}");

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(OneRead));
            Assert.That(reads[0].ArgumentsJson, Is.EqualTo("""{"resultIndex":0,"skip":0,"limit":100}"""));
            Assert.That(outcome.Data!["results"]!.AsArray(), Has.Count.EqualTo(3));
            Assert.That(outcome.Data["results"]![0]!["total"]!["$numberDecimal"]!.GetValue<string>(), Is.EqualTo("10.50"));
            Assert.That(outcome.Data.ContainsKey("executionId"), Is.False, "executionId e tabId ficam na auditoria");
            Assert.That((outcome.Cut, outcome.Next), Is.EqualTo((false, (JsonObject?)null)));
        });
    }

    [Test]
    public void WithoutLimitGetResultsSendsTheDocumentsThatFitAndPointsRightAfterThem()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.GetResults, "{}", Scope(maximumBytes: 500));

        var kept = outcome.Data!["results"]!.AsArray().Count;
        Assert.Multiple(() =>
        {
            Assert.That(kept, Is.InRange(1, 2));
            Assert.That(outcome.Cut, Is.True);
            Assert.That(outcome.Next!.ToJsonString(), Is.EqualTo($$"""{"resultIndex":0,"skip":{{kept}}}"""));
            Assert.That(Bytes(outcome), Is.LessThanOrEqualTo(500), "a mensagem inteira, com o next, cabe no orçamento");
        });
    }

    [Test]
    public void ALimitIsACeilingAndTheNextPageKeepsIt()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.GetResults, """{"skip":1,"limit":1}""");

        Assert.Multiple(() =>
        {
            Assert.That(reads[0].ArgumentsJson, Is.EqualTo("""{"resultIndex":0,"skip":1,"limit":1}"""));
            Assert.That(outcome.Data!["results"]![0]!["status"]!.GetValue<string>(), Is.EqualTo("novo"));
            Assert.That(outcome.Cut, Is.False, "outra página não é corte");
            Assert.That(outcome.Next!.ToJsonString(), Is.EqualTo("""{"resultIndex":0,"skip":2,"limit":1}"""));
        });
    }

    [Test]
    public void FieldsProjectNestedPathsAndArraysBeforeTheBudget()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.GetResults, """{"fields":["cliente.email","itens.sku"],"limit":2}""");

        AssertData(outcome, """
            {"results":[{"cliente":{"email":"ana@example.com"},"itens":[{"sku":"S-1"},{"sku":"S-2"}]},
                        {"cliente":{"email":"bia@example.com"},"itens":[{"sku":"S-3"}]}]}
            """);
        Assert.That(outcome.Next!.ToJsonString(), Is.EqualTo("""{"resultIndex":0,"skip":2,"limit":2,"fields":["cliente.email","itens.sku"]}"""));
    }

    [Test]
    public void ProjectionKeepsExtendedJsonValuesWhole()
    {
        var document = JsonNode.Parse(Orders[0])!.AsObject();

        var projected = LocalAgentResultProjection.Project(document, ProjectedPaths);

        Assert.That(projected.ToJsonString(), Is.EqualTo(
            """{"_id":{"$oid":"6650a0000000000000000001"},"itens":[{"qtd":{"$numberInt":"1"}},{"qtd":{"$numberInt":"2"}}]}"""));
    }

    [Test]
    public void AFieldNoDocumentHasComesBackWithTheClosestPaths()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.GetResults, """{"fields":["cliente.emial"]}""");

        Assert.Multiple(() =>
        {
            Assert.That(outcome.ErrorCode, Is.EqualTo(LocalAgentToolsV2.UnknownField));
            Assert.That(outcome.Candidates![0], Is.EqualTo("cliente.email"));
        });
        var message = LocalAgentToolResponseV2.BuildComposed(AgentToolCatalogV2.GetResults, """{"fields":["cliente.emial"]}""", outcome,
            new(6144, false, AgentToolResultFormat.Automatic));
        Assert.That(message.Text, Does.Contain("Um caminho de fields não aparece nos documentos"));
    }

    [Test]
    public void ASparseFieldOnAPartialPageIsNotAnError()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.GetResults, """{"fields":["cupom"],"skip":1}""");

        Assert.Multiple(() =>
        {
            Assert.That(outcome.ErrorCode, Is.Null);
            Assert.That(outcome.Data!["results"]!.AsArray().Select(static item => item!.AsObject().Count), Is.All.Zero);
        });
    }

    [Test]
    public void WithoutACapturedExecutionTheResultToolsSaySo()
    {
        static string Empty(LocalAgentV1Read read) => read.Name == GetQueryResults ? Page([], available: false) : Diagnostics("", available: false);

        foreach (var tool in ResultTools)
        {
            var (outcome, _) = Drive(tool, "{}", answer: Empty);
            Assert.That(outcome.ErrorCode, Is.EqualTo(LocalAgentToolsV2.NoCapturedExecution), tool);
            var message = LocalAgentToolResponseV2.BuildComposed(tool, "{}", outcome, new(6144, false, AgentToolResultFormat.Automatic));
            Assert.That(message.Text, Does.Contain("Peça ao usuário que execute a consulta"), tool);
        }
    }

    [Test]
    public void AResultIndexPastTheSetsKeepsTheHandlersCodeWithAHint()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.GetResults, """{"resultIndex":3}""", error: static _ => AgentToolValidation.InvalidArguments);

        Assert.That((outcome.ErrorCode, outcome.Hint), Is.EqualTo((AgentToolValidation.InvalidArguments,
            "resultIndex não existe na execução capturada. Chame com {} para o primeiro conjunto de resultados.")));
    }

    [Test]
    public void WithoutTheSourceInThePlanNothingIsRead()
    {
        foreach (var tool in ResultTools)
        {
            var (outcome, reads) = Drive(tool, "{}", Scope([GetWorkspaceContext]));
            Assert.That((outcome.ErrorCode, reads.Count), Is.EqualTo((AgentToolValidation.PermissionDenied, 0)), tool);
        }
    }

    [Test]
    public void ADocumentAloneOverTheBudgetIsResultTooLarge()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.GetResults, "{}", Scope(maximumBytes: 120));

        Assert.That(outcome.ErrorCode, Is.EqualTo(AgentToolValidation.ResultTooLarge));
    }

    [Test]
    public void AnEmptyFieldsListIsRefusedByTheSchema()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.GetResults, """{"fields":[]}""");
        var error = LocalAgentToolGuidance.Error(AgentToolCatalogV2.GetResults, AgentToolValidation.InvalidArguments, null, """{"fields":[]}""", catalogV2: true);

        Assert.Multiple(() =>
        {
            Assert.That((outcome.ErrorCode, reads.Count), Is.EqualTo((AgentToolValidation.InvalidArguments, 0)));
            Assert.That(error["field"]!.GetValue<string>(), Is.EqualTo("fields"));
            Assert.That(error["expected"]!.GetValue<string>(), Is.EqualTo("lista de 1 a 32 textos"));
        });
    }

    [Test]
    public void SummarizeResultsGivesPathsTypesAndFrequenciesWithoutValues()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.SummarizeResults, "{}");

        Assert.That(reads, Has.Count.EqualTo(1));
        AssertData(outcome, """
            {"docs":3,"fields":["_id:objectid 100%","cliente:object 100%","cliente.email:string 100%","cliente.nome:string 100%",
              "itens:array 100%","status:string 100%","total:decimal128|double 100%","itens[].qtd:int32? 66%","itens[].sku:string? 66%",
              "cupom:string? 33%"]}
            """);
        Assert.Multiple(() =>
        {
            Assert.That(outcome.Data!.ToJsonString(), Does.Not.Contain("ana@example.com").And.Not.Contain("PRIMEIRA10"));
            Assert.That(outcome.Cut, Is.False);
        });
    }

    [Test]
    public void SummarizeResultsReadsEveryPageUpToItsCap()
    {
        var pages = 0;
        string Endless(LocalAgentV1Read read)
        {
            pages++;
            return Page(Orders, hasMore: true);
        }

        var (complete, completeReads) = Drive(AgentToolCatalogV2.SummarizeResults, "{}",
            answer: read => JsonNode.Parse(read.ArgumentsJson)!["skip"]!.GetValue<int>() == 0 ? Page(Orders.Take(2), hasMore: true) : Page(Orders.Skip(2)));
        var (capped, _) = Drive(AgentToolCatalogV2.SummarizeResults, "{}", answer: Endless);

        Assert.Multiple(() =>
        {
            Assert.That(completeReads.Select(static read => read.ArgumentsJson), Is.EqualTo(TwoPages));
            Assert.That((complete.Data!["docs"]!.GetValue<int>(), complete.Cut), Is.EqualTo((3, false)));
            Assert.That(pages, Is.EqualTo(LocalAgentToolV2Run.SummaryPages));
            Assert.That((capped.Data!["docs"]!.GetValue<int>(), capped.Cut), Is.EqualTo((15, true)), "páginas não lidas tornam o resumo parcial");
        });
    }

    [Test]
    public void SummarizeResultsDropsTheRarestFieldsFirst()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.SummarizeResults, "{}", Scope(maximumBytes: 200));

        var fields = outcome.Data!["fields"]!.AsArray().Select(static item => item!.GetValue<string>()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(fields, Is.Not.Empty.And.All.EndsWith("100%"));
            Assert.That(outcome.Data["fieldsOmitted"]!.GetValue<int>(), Is.EqualTo(10 - fields.Count));
            Assert.That(outcome.Cut, Is.True);
            Assert.That(Bytes(outcome), Is.LessThanOrEqualTo(200));
        });
    }

    [Test]
    public void GetDiagnosticsGivesTheFirstErrorLineAndTheLastMessages()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.GetDiagnostics, "{}",
            answer: static _ => Diagnostics("conectando\r\n\r\nlendo lote 1\nfalhou no lote 2\n", "E11000 duplicate key\n   at insertOne"));

        Assert.That(reads.Single().ArgumentsJson, Is.EqualTo("{}"));
        AssertData(outcome, """
            {"status":"Failed","code":"E11000","error":"E11000 duplicate key","tail":["conectando","lendo lote 1","falhou no lote 2"]}
            """);
    }

    [Test]
    public void GetDiagnosticsKeepsTheEndOfTheLogInsideTheBudget()
    {
        var log = string.Join('\n', Enumerable.Range(1, 200).Select(static line => $"linha {line} do log"));
        var (outcome, _) = Drive(AgentToolCatalogV2.GetDiagnostics, "{}", Scope(maximumBytes: 300), answer: _ => Diagnostics(log));

        var tail = outcome.Data!["tail"]!.AsArray().Select(static item => item!.GetValue<string>()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(tail[^1], Is.EqualTo("linha 200 do log"));
            Assert.That(outcome.Data["tailOmitted"]!.GetValue<int>(), Is.EqualTo(200 - tail.Count));
            Assert.That(outcome.Cut, Is.True);
            Assert.That(Bytes(outcome), Is.LessThanOrEqualTo(300));
        });
    }

    [Test]
    public void ALastLineLongerThanTheBudgetKeepsItsEnd()
    {
        var line = new string('x', 2000) + " erro no fim";
        var (outcome, _) = Drive(AgentToolCatalogV2.GetDiagnostics, "{}", Scope(maximumBytes: 300), answer: _ => Diagnostics(line));

        var kept = outcome.Data!["tail"]![0]!.GetValue<string>();
        Assert.Multiple(() =>
        {
            Assert.That(kept, Does.StartWith("…").And.EndWith(" erro no fim"));
            Assert.That(outcome.Cut, Is.True);
            Assert.That(Bytes(outcome), Is.LessThanOrEqualTo(300));
        });
    }
}
