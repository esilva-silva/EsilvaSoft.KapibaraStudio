using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Package 2 of kapibara-tools-v2: describe_target, find_fields, list_names and get_indexes, composed in the local session
/// over reads of their v1 sources in the plan (docs/MVP/contratos/tools-agentes-v2.md).
/// </summary>
[TestFixture]
public sealed class LocalAgentToolsV2Tests
{
    private static readonly Guid Connection = Guid.Parse("6f1c2d3e-4b5a-4c6d-8e7f-001122334455");
    private static readonly string[] Metadata =
        [GetWorkspaceContext, GetCachedSchema, GetIndexes, GetSearchIndexes, ListDatabases, ListCollections];

    private const string Workspace = """
        {"workspaceFolder":null,"activeFile":{"name":"pedidos.js","relativePath":"pedidos.js","insideWorkspace":true,"excluded":false},
         "tab":{"connectionId":"6f1c2d3e-4b5a-4c6d-8e7f-001122334455","database":"loja","collection":"pedidos","connectionInScope":true}}
        """;

    private const string Schema = """
        {"available":true,"source":"sampled","freshness":"fresh","sampleSize":200,"truncated":false,"fields":[
         {"path":"total","types":[{"type":"decimal","count":150},{"type":"double","count":50}],"primaryType":"decimal","occurrence":1},
         {"path":"cancelamento.motivo","types":[{"type":"string","count":20}],"primaryType":"string","occurrence":0.1},
         {"path":"_id","types":[{"type":"objectId","count":200}],"primaryType":"objectId","occurrence":1},
         {"path":"itens","types":[{"type":"array","count":200}],"primaryType":"array","occurrence":1},
         {"path":"itens.sku","types":[{"type":"string","count":200}],"primaryType":"string","occurrence":1},
         {"path":"cliente.endereço.rua","types":[{"type":"string","count":180}],"primaryType":"string","occurrence":0.9}]}
        """;

    private const string Indexes = """
        {"indexes":[{"name":"_id_","keyFields":["_id"],"keyDirections":["1"],"unique":false,"sparse":false,"hidden":false},
         {"name":"cliente.email_1","keyFields":["cliente.email","criadoEm"],"keyDirections":["1","-1"],"unique":true,"sparse":false,
          "hidden":false,"ttlSeconds":3600,"partialFilterFields":["status"]}],"truncated":false}
        """;

    private const string SearchIndexes = """
        {"indexes":[{"name":"default","type":"search","status":"READY","queryable":true,"fieldPaths":["titulo","descricao"]}],"truncated":false}
        """;

    private static readonly string[] Candidates = ["pedidos", "produtos"];
    private static readonly string[] WithoutTabMetadata = ["find_fields", "list_names", "get_indexes", "validate_query", "mongo_reference"];
    private static readonly string[] CollectionsOnly = [ListCollections];
    private static readonly string[] BothIndexReads = [GetIndexes, GetSearchIndexes];
    private static readonly string[] DescribeReads = [GetWorkspaceContext, GetCachedSchema, GetIndexes, GetSearchIndexes];

    private static LocalAgentToolV2Scope Scope(string[]? plan = null, int maximumBytes = 6144, bool tab = true) =>
        new(Connection, tab ? "loja" : null, tab ? "pedidos" : null, (plan ?? Metadata).ToHashSet(StringComparer.Ordinal), true, maximumBytes);

    private static string Answer(LocalAgentV1Read read) => read.Name switch
    {
        GetWorkspaceContext => Workspace,
        GetCachedSchema => Schema,
        GetIndexes => Indexes,
        GetSearchIndexes => SearchIndexes,
        ListDatabases => """{"names":["admin","loja","logistica"],"truncated":false}""",
        ListCollections => """{"names":["clientes","pedidos","produtos"],"truncated":false}""",
        _ => throw new InvalidOperationException(read.Name),
    };

    private static (LocalAgentToolV2Outcome Outcome, List<LocalAgentV1Read> Reads) Drive(string tool, string arguments,
        LocalAgentToolV2Scope? scope = null, Func<LocalAgentV1Read, AgentToolResultStatus>? status = null,
        Func<LocalAgentV1Read, string?>? answer = null, Func<LocalAgentV1Read, string?>? error = null)
    {
        var run = LocalAgentToolV2Run.Start(tool, arguments, scope ?? Scope());
        var reads = new List<LocalAgentV1Read>();
        foreach (var read in run.Reads)
        {
            reads.Add(read);
            var state = status?.Invoke(read) ?? AgentToolResultStatus.Succeeded;
            run.Last = new AgentToolResult(AgentSessionId.New(), AgentTurnId.New(), AgentToolCallId.New(), state,
                state == AgentToolResultStatus.Succeeded ? (answer ?? Answer)(read) : null, error?.Invoke(read));
        }
        return (run.Outcome!, reads);
    }

    private static void AssertData(LocalAgentToolV2Outcome outcome, string expected) =>
        Assert.That(JsonNode.DeepEquals(outcome.Data, JsonNode.Parse(expected)), Is.True, outcome.Data?.ToJsonString() ?? outcome.ErrorCode);

    [Test]
    public void DescribeTargetAnswersFieldsIndexesAndActiveFileInOneCall()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.DescribeTarget, "{}");

        Assert.That(reads.Select(static read => read.Name), Is.EqualTo(DescribeReads));
        Assert.That(reads.Skip(1).Select(static read => JsonNode.Parse(read.ArgumentsJson)!["connectionId"]!.GetValue<string>()),
            Is.All.EqualTo(Connection.ToString("D")), "a conexão vem da aba, sem passar pelo modelo");
        AssertData(outcome, """
            {"target":"loja.pedidos","schema":"sampled","stale":false,"sample":200,
             "fields":["_id:objectid","itens:array","itens[].sku:string","total:decimal128|double","cliente.endereço.rua:string?",
               "cancelamento.motivo:string?"],
             "indexes":["_id_:{_id:1}","cliente.email_1:{cliente.email:1,criadoEm:-1} unique ttl=3600 partial(status)",
               "search default:READY queryable [titulo,descricao]"],
             "activeFile":{"name":"pedidos.js","editable":true}}
            """);
        Assert.That(outcome.Cut, Is.False);
    }

    [Test]
    public void WithoutTheSchemaConsentDescribeTargetSaysSoAndNeverReadsTheSchema()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.DescribeTarget, "{}", Scope([GetWorkspaceContext, GetIndexes]));

        Assert.That(reads.Select(static read => read.Name), Does.Not.Contain(GetCachedSchema).And.Not.Contain(GetSearchIndexes));
        Assert.Multiple(() =>
        {
            Assert.That(outcome.Data!["fields"], Is.Null);
            Assert.That(outcome.Data!["fieldsReason"]!.GetValue<string>(), Is.EqualTo("SchemaConsentOff"));
            Assert.That(outcome.Data!["indexes"]!.AsArray(), Has.Count.EqualTo(2));
        });
    }

    [Test]
    public void ASmallBudgetDropsTheLeastFrequentFieldsFirst()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.DescribeTarget, "{}", Scope(maximumBytes: 420));

        var fields = outcome.Data!["fields"]!.AsArray().Select(static field => field!.GetValue<string>()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(outcome.Cut, Is.True);
            Assert.That(fields, Has.Count.LessThan(6).And.Count.GreaterThan(0));
            Assert.That(fields[0], Is.EqualTo("_id:objectid"));
            Assert.That(fields, Does.Not.Contain("cancelamento.motivo:string?"), "o campo menos frequente sai primeiro");
            Assert.That(outcome.Data!["fieldsOmitted"]!.GetValue<int>(), Is.EqualTo(6 - fields.Count));
            Assert.That(outcome.Data!.ToJsonString().Length + LocalAgentToolsV2.EnvelopeBytes, Is.LessThanOrEqualTo(420 + 8));
        });
    }

    [Test]
    public void WithoutATabConnectionEveryMetadataToolAnswersNoTargetWithoutReading()
    {
        var scope = new LocalAgentToolV2Scope(null, null, null, Metadata.ToHashSet(StringComparer.Ordinal), false, 6144);
        foreach (var tool in LocalAgentToolsV2.Metadata)
        {
            var arguments = tool == AgentToolCatalogV2.FindFields ? """{"query":"email"}""" : "{}";
            var (outcome, reads) = Drive(tool, arguments, scope);
            Assert.That((outcome.ErrorCode, reads.Count), Is.EqualTo((LocalAgentToolsV2.NoTarget, 0)), tool);
        }
    }

    [Test]
    public void WithoutTheTabMetadataTheModelNamesTheTarget()
    {
        var hidden = Scope(tab: false);
        Assert.That(Drive(AgentToolCatalogV2.GetIndexesV2, "{}", hidden).Outcome.ErrorCode, Is.EqualTo(LocalAgentToolsV2.NoTarget));
        var (named, _) = Drive(AgentToolCatalogV2.ListNames, """{"database":"loja"}""", hidden);
        AssertData(named, """{"kind":"collections","database":"loja","names":["clientes","pedidos","produtos"]}""");
    }

    [Test]
    public void ANamedCollectionThatDoesNotExistComesBackWithTheClosestAuthorizedNames()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.GetIndexesV2, """{"collection":"pedido"}""");

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(CollectionsOnly), "o índice não é lido");
            Assert.That(outcome.ErrorCode, Is.EqualTo(LocalAgentToolsV2.UnknownCollection));
            Assert.That(outcome.Candidates![0], Is.EqualTo("pedidos"));
        });
    }

    [Test]
    public void ANamedDatabaseThatDoesNotExistComesBackWithTheClosestAuthorizedNames()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.DescribeTarget, """{"database":"lojas","collection":"pedidos"}""");

        Assert.That((outcome.ErrorCode, outcome.Candidates![0]), Is.EqualTo((LocalAgentToolsV2.UnknownDatabase, "loja")));
    }

    [Test]
    public void ListNamesPagesWithReadyArgumentsAndFiltersByPrefix()
    {
        var (first, reads) = Drive(AgentToolCatalogV2.ListNames, """{"prefix":"p"}""",
            answer: static _ => """{"names":["pagamentos","clientes","pedidos"],"truncated":true}""");

        Assert.Multiple(() =>
        {
            Assert.That(JsonNode.Parse(reads.Single().ArgumentsJson)!["skip"]!.GetValue<int>(), Is.Zero);
            AssertData(first, """{"kind":"collections","database":"loja","names":["pagamentos","pedidos"]}""");
            Assert.That(first.Next!.ToJsonString(), Is.EqualTo("""{"prefix":"p","skip":3}"""), "a página seguinte começa depois da página v1 inteira");
        });

        var (databases, _) = Drive(AgentToolCatalogV2.ListNames, """{"kind":"databases"}""");
        AssertData(databases, """{"kind":"databases","names":["admin","loja","logistica"]}""");
        Assert.That(databases.Next, Is.Null);
    }

    [Test]
    public void ListNamesCutForTheBudgetResumesRightAfterTheLastNameShown()
    {
        var names = Enumerable.Range(0, 40).Select(static index => $"colecao_{index:D2}").ToArray();
        var page = new JsonObject { ["names"] = new JsonArray([.. names.Select(static name => (JsonNode?)name)]), ["truncated"] = false };

        var (outcome, _) = Drive(AgentToolCatalogV2.ListNames, """{"skip":100}""", Scope(maximumBytes: 300), answer: _ => page.ToJsonString());

        var shown = outcome.Data!["names"]!.AsArray().Count;
        Assert.Multiple(() =>
        {
            Assert.That(outcome.Cut, Is.True);
            Assert.That(shown, Is.InRange(1, 39));
            Assert.That(outcome.Next!["skip"]!.GetValue<int>(), Is.EqualTo(100 + shown));
        });
    }

    [Test]
    public void AToolOutsideThePlanIsNeverReadAnotherWay()
    {
        var (names, reads) = Drive(AgentToolCatalogV2.ListNames, "{}", Scope([ListDatabases]));
        Assert.That((names.ErrorCode, reads.Count), Is.EqualTo((AgentToolValidation.PermissionDenied, 0)));

        var (indexes, indexReads) = Drive(AgentToolCatalogV2.GetIndexesV2, """{"kind":"search"}""", Scope([GetIndexes]));
        Assert.That((indexes.ErrorCode, indexReads.Count), Is.EqualTo((AgentToolValidation.PermissionDenied, 0)));

        var (target, targetReads) = Drive(AgentToolCatalogV2.DescribeTarget, "{}", Scope([GetCachedSchema]));
        Assert.That((target.ErrorCode, targetReads.Count), Is.EqualTo((AgentToolValidation.PermissionDenied, 0)));

        var (fields, fieldReads) = Drive(AgentToolCatalogV2.FindFields, """{"query":"email"}""", Scope([GetWorkspaceContext]));
        Assert.That((fields.ErrorCode, fieldReads.Count), Is.EqualTo((AgentToolValidation.PermissionDenied, 0)));
    }

    [Test]
    public void ADeploymentWithoutAtlasSearchStillAnswersTheRegularIndexes()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.GetIndexesV2, "{}",
            status: static read => read.Name == GetSearchIndexes ? AgentToolResultStatus.Failed : AgentToolResultStatus.Succeeded,
            error: static read => read.Name == GetSearchIndexes ? "ExecutionFailed" : null);

        Assert.That(reads.Select(static read => read.Name), Is.EqualTo(BothIndexReads));
        AssertData(outcome, """
            {"target":"loja.pedidos","indexes":["_id_:{_id:1}","cliente.email_1:{cliente.email:1,criadoEm:-1} unique ttl=3600 partial(status)"]}
            """);
    }

    [Test]
    public void FindFieldsMatchesPathSegmentsWithoutAccentsOrCase()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.FindFields, """{"query":"ENDERECO"}""");
        AssertData(outcome, """{"target":"loja.pedidos","fields":["cliente.endereço.rua:string?"],"matches":1}""");

        var (ranked, _) = Drive(AgentToolCatalogV2.FindFields, """{"query":"it","limit":1}""");
        AssertData(ranked, """{"target":"loja.pedidos","fields":["itens:array"],"matches":2}""");
    }

    [Test]
    public void FindFieldsWithoutAMatchSuggestsTheClosestPaths()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.FindFields, """{"query":"totl"}""");

        Assert.That((outcome.ErrorCode, outcome.Candidates![0]), Is.EqualTo((LocalAgentToolsV2.UnknownField, "total")));
    }

    [Test]
    public void FindFieldsWithoutACachedSchemaSaysWhy()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.FindFields, """{"query":"email"}""",
            answer: static _ => """{"available":false,"source":"none","reason":"NoCachedSchema","fields":[],"truncated":false}""");

        AssertData(outcome, """{"target":"loja.pedidos","fields":null,"fieldsReason":"NoCachedSchema"}""");
    }

    [TestCase(AgentToolCatalogV2.ListNames, """{"connectionId":"6f1c2d3e-4b5a-4c6d-8e7f-001122334455"}""")]
    [TestCase(AgentToolCatalogV2.ListNames, """{"kind":"views"}""")]
    [TestCase(AgentToolCatalogV2.FindFields, "{}")]
    [TestCase(AgentToolCatalogV2.GetIndexesV2, """{"collection":"a","collection":"b"}""")]
    [TestCase(AgentToolCatalogV2.DescribeTarget, "[]")]
    public void ArgumentsOutsideTheV2SchemaAreRefusedBeforeAnyRead(string tool, string arguments)
    {
        var (outcome, reads) = Drive(tool, arguments);

        Assert.That((outcome.ErrorCode, reads.Count), Is.EqualTo((AgentToolValidation.InvalidArguments, 0)));
    }

    [Test]
    public void ACancelledReadOrASpentTurnBudgetEndsTheCall()
    {
        var (cancelled, reads) = Drive(AgentToolCatalogV2.DescribeTarget, "{}",
            status: static read => read.Name == GetCachedSchema ? AgentToolResultStatus.Cancelled : AgentToolResultStatus.Succeeded);
        Assert.That((cancelled.Cancelled, reads.Count), Is.EqualTo((true, 2)));

        var (limited, _) = Drive(AgentToolCatalogV2.DescribeTarget, "{}",
            status: static read => read.Name == GetIndexes ? AgentToolResultStatus.Failed : AgentToolResultStatus.Succeeded,
            error: static read => read.Name == GetIndexes ? "ToolCallLimitExceeded" : null);
        Assert.That(limited.ErrorCode, Is.EqualTo("ToolCallLimitExceeded"));
    }

    [Test]
    public void AnErrorMessageCarriesTheV2HintAndTheCandidates()
    {
        var message = LocalAgentToolResponseV2.BuildComposed(AgentToolCatalogV2.GetIndexesV2, """{"collection":"pedido"}""",
            new(null, ErrorCode: LocalAgentToolsV2.UnknownCollection, Candidates: ["pedidos", "produtos"]),
            new(6144, false, AgentToolResultFormat.Automatic));

        var error = JsonNode.Parse(message.Text)!["error"]!;
        Assert.Multiple(() =>
        {
            Assert.That(error["code"]!.GetValue<string>(), Is.EqualTo(LocalAgentToolsV2.UnknownCollection));
            Assert.That(error["hint"]!.GetValue<string>(), Does.Contain("list_names").And.Not.Contain("list_connections"));
            Assert.That(error["candidates"]!.AsArray().Select(static item => item!.GetValue<string>()), Is.EqualTo(Candidates));
        });

        var denied = LocalAgentToolResponseV2.BuildComposed(AgentToolCatalogV2.GetIndexesV2, "{}",
            new(null, ErrorCode: AgentToolValidation.PermissionDenied), new(6144, false, AgentToolResultFormat.Automatic));
        Assert.That(denied.Text, Does.Not.Contain("list_connections").And.Not.Contain("ids"), "no v2 não há ids de conexão");
    }

    [Test]
    public void ASuccessMessageKeepsTheNextTheToolDecided()
    {
        var message = LocalAgentToolResponseV2.BuildComposed(AgentToolCatalogV2.ListNames, "{}",
            new(new JsonObject { ["kind"] = "collections", ["database"] = "loja", ["names"] = new JsonArray("a", "b") },
                Next: new JsonObject { ["skip"] = 2 }),
            new(6144, false, AgentToolResultFormat.Automatic));

        Assert.That(message.Text, Is.EqualTo("""{"ok":true,"cut":false,"next":{"skip":2},"data":{"kind":"collections","database":"loja","names":["a","b"]}}"""));
    }

    [Test]
    public void TheV2MetadataToolsReplaceTheV1ToolsThatNeedAConnectionId()
    {
        var announced = AgentToolCatalogV2.Announced([ListConnections, ListDatabases, GetCachedSchema, GetIndexes], AgentToolCatalogV2.Implemented.Contains);

        Assert.That(announced, Is.EqualTo(WithoutTabMetadata),
            "sem metadados da aba não há describe_target, e get_cached_schema sai mesmo assim: pediria o id da conexão");
    }
}
