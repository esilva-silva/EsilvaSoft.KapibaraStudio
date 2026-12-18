using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Package 4 of kapibara-tools-v2: validate_query over the cached schema of its target and mongo_reference over the
/// language catalog, composed in the local session (docs/MVP/contratos/tools-agentes-v2.md).
/// </summary>
[TestFixture]
public sealed class LocalAgentToolsV2QueryTests
{
    private static readonly Guid Connection = Guid.Parse("6f1c2d3e-4b5a-4c6d-8e7f-001122334455");
    private static readonly string[] Plan = [GetWorkspaceContext, GetCachedSchema];
    private static readonly string[] SchemaRead = [GetCachedSchema];
    private static readonly string[] LookupKeys = ["from", "localField", "foreignField", "let", "pipeline", "as"];

    private const string Schema = """
        {"available":true,"source":"sampled","freshness":"fresh","sampleSize":200,"truncated":false,"fields":[
         {"path":"_id","types":[{"type":"objectId","count":200}],"primaryType":"objectId","occurrence":1},
         {"path":"status","types":[{"type":"string","count":200}],"primaryType":"string","occurrence":1},
         {"path":"total","types":[{"type":"decimal","count":200}],"primaryType":"decimal","occurrence":1},
         {"path":"cliente","types":[{"type":"object","count":200}],"primaryType":"object","occurrence":1},
         {"path":"cliente.email","types":[{"type":"string","count":200}],"primaryType":"string","occurrence":1},
         {"path":"itens","types":[{"type":"array","count":200}],"primaryType":"array","occurrence":1},
         {"path":"itens.sku","types":[{"type":"string","count":200}],"primaryType":"string","occurrence":1}]}
        """;

    private static LocalAgentToolV2Scope Scope(string[]? plan = null, int maximumBytes = 6144, bool tab = true) =>
        new(tab ? Connection : null, tab ? "loja" : null, tab ? "pedidos" : null, (plan ?? Plan).ToHashSet(StringComparer.Ordinal), false, maximumBytes);

    private static (LocalAgentToolV2Outcome Outcome, List<LocalAgentV1Read> Reads) Drive(string tool, string arguments,
        LocalAgentToolV2Scope? scope = null, Func<LocalAgentV1Read, string>? answer = null)
    {
        var run = LocalAgentToolV2Run.Start(tool, arguments, scope ?? Scope());
        var reads = new List<LocalAgentV1Read>();
        foreach (var read in run.Reads)
        {
            reads.Add(read);
            run.Last = new AgentToolResult(AgentSessionId.New(), AgentTurnId.New(), AgentToolCallId.New(), AgentToolResultStatus.Succeeded,
                (answer ?? (_ => Schema))(read));
        }
        return (run.Outcome!, reads);
    }

    private static string Validate(string code) => new JsonObject { ["code"] = code }.ToJsonString();

    private static void AssertData(LocalAgentToolV2Outcome outcome, string expected) =>
        Assert.That(JsonNode.DeepEquals(outcome.Data, JsonNode.Parse(expected)), Is.True, outcome.Data?.ToJsonString() ?? outcome.ErrorCode);

    [Test]
    public void ValidateQueryChecksTheTabCollectionAgainstItsCachedSchema()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.ValidateQuery, Validate("db.pedidos.find({ \"cliente.emial\": 1, status: { $regexp: \"^p\" } })"));

        Assert.That(reads.Select(static read => read.Name), Is.EqualTo(SchemaRead));
        Assert.That(reads[0].ArgumentsJson, Is.EqualTo($$"""{"connectionId":"{{Connection:D}}","database":"loja","collection":"pedidos"}"""));
        AssertData(outcome, """
            {"valid":false,"target":"loja.pedidos","issues":[
              {"at":"1:19","kind":"UnknownField","msg":"cliente.emial","fix":"cliente.email"},
              {"at":"1:49","kind":"UnknownOperator","msg":"$regexp","fix":"$regex"}]}
            """);
    }

    [Test]
    public void AValidQuerySaysSoWithItsTarget()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.ValidateQuery,
            Validate("db.pedidos.aggregate([{ $unwind: \"$itens\" }, { $group: { _id: \"$itens.sku\", n: { $sum: 1 } } }, { $sort: { n: -1 } }])"));

        AssertData(outcome, """{"valid":true,"target":"loja.pedidos","issues":[]}""");
        Assert.That(outcome.Cut, Is.False);
    }

    [Test]
    public void TheCollectionTheCodeNamesIsTheOneRead()
    {
        var (_, fromCode) = Drive(AgentToolCatalogV2.ValidateQuery, Validate("db.getSiblingDB(\"legado\").eventos.find({})"));
        var (_, fromArgument) = Drive(AgentToolCatalogV2.ValidateQuery, """{"code":"{ status: 1 }","collection":"clientes"}""");

        Assert.Multiple(() =>
        {
            Assert.That(fromCode[0].ArgumentsJson, Does.Contain("\"database\":\"legado\",\"collection\":\"eventos\""));
            Assert.That(fromArgument[0].ArgumentsJson, Does.Contain("\"database\":\"loja\",\"collection\":\"clientes\""));
        });
    }

    [Test]
    public void WithoutTheSchemaConsentOnlyNamesAndSyntaxAreChecked()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.ValidateQuery, Validate("db.pedidos.find({ qualquer: { $gtt: 1 } })"), Scope([GetWorkspaceContext]));

        Assert.That(reads, Is.Empty);
        AssertData(outcome, """
            {"valid":false,"fieldsReason":"SchemaConsentOff","issues":[{"at":"1:31","kind":"UnknownOperator","msg":"$gtt","fix":"$gt"}]}
            """);
    }

    [Test]
    public void AnUncachedSchemaOrNoTargetLeavesFieldsUnchecked()
    {
        var (uncached, _) = Drive(AgentToolCatalogV2.ValidateQuery, Validate("db.pedidos.find({ qualquer: 1 })"),
            answer: static _ => """{"available":false,"source":"none","freshness":"none","sampleSize":0,"truncated":false,"fields":[]}""");
        var (noTab, reads) = Drive(AgentToolCatalogV2.ValidateQuery, Validate("{ qualquer: 1 }"), Scope(tab: false));

        Assert.Multiple(() =>
        {
            Assert.That(uncached.Data!["valid"]!.GetValue<bool>(), Is.True);
            Assert.That(uncached.Data["fieldsReason"]!.GetValue<string>(), Is.Not.Empty);
            Assert.That(reads, Is.Empty);
            AssertData(noTab, """{"valid":true,"fieldsReason":"NoCollection","issues":[]}""");
        });
    }

    [Test]
    public void IssuesPastTheBudgetAreCountedAndCut()
    {
        var code = "db.pedidos.find({ " + string.Join(", ", Enumerable.Range(1, 60).Select(static n => $"campo{n}: 1")) + " })";

        var (outcome, _) = Drive(AgentToolCatalogV2.ValidateQuery, Validate(code), Scope(maximumBytes: 600));

        var kept = outcome.Data!["issues"]!.AsArray().Count;
        Assert.Multiple(() =>
        {
            Assert.That(kept, Is.InRange(1, 59));
            Assert.That(outcome.Data["issuesOmitted"]!.GetValue<int>(), Is.EqualTo(60 - kept));
            Assert.That((outcome.Cut, outcome.Data["valid"]!.GetValue<bool>()), Is.EqualTo((true, false)));
            Assert.That(LocalAgentToolResponseV2.MessageBytes(outcome.Data, true, null), Is.LessThanOrEqualTo(600));
        });
    }

    [Test]
    public void WithoutASourceInThePlanValidateQueryIsDenied()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.ValidateQuery, Validate("{}"), Scope([GetQueryResults]));

        Assert.That((outcome.ErrorCode, reads.Count), Is.EqualTo((AgentToolValidation.PermissionDenied, 0)));
    }

    [Test]
    public void MongoReferenceByNameGivesUseKeysAndExampleWithoutReads()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.MongoReference, """{"name":"lookup"}""", Scope([GetQueryResults]));

        Assert.That(reads, Is.Empty);
        Assert.Multiple(() =>
        {
            Assert.That(outcome.Data!["name"]!.GetValue<string>(), Is.EqualTo("$lookup"));
            Assert.That(outcome.Data["entries"]![0]!["use"]!.GetValue<string>(), Is.EqualTo("estágio"));
            Assert.That(outcome.Data["entries"]![0]!["keys"]!.AsArray().Select(static key => key!.GetValue<string>()), Is.EquivalentTo(LookupKeys));
            Assert.That(outcome.Data["example"]!.GetValue<string>(),
                Is.EqualTo("{ $lookup: { from: \"colecao\", localField: \"…\", foreignField: \"…\", as: \"resultado\" } }"));
        });
    }

    [Test]
    public void ANameUsedInSeveralPlacesListsEachUse()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.MongoReference, """{"name":"$and"}""");

        Assert.That(outcome.Data!["entries"]!.AsArray().Select(static entry => entry!["use"]!.GetValue<string>()),
            Does.Contain("filtro").And.Contain("expressão"));
    }

    [Test]
    public void AnUnknownNameComesBackWithTheClosestNames()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.MongoReference, """{"name":"$regexp"}""");
        var message = LocalAgentToolResponseV2.BuildComposed(AgentToolCatalogV2.MongoReference, """{"name":"$regexp"}""", outcome,
            new(6144, false, AgentToolResultFormat.Automatic));

        Assert.Multiple(() =>
        {
            Assert.That(outcome.ErrorCode, Is.EqualTo(LocalAgentToolsV2.UnknownName));
            Assert.That(outcome.Candidates![0], Is.EqualTo("$regex"));
            Assert.That(message.Text, Does.Contain("Esse nome não está na referência"));
        });
    }

    [Test]
    public void MongoReferenceByDescriptionFindsTheStage()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.MongoReference, """{"query":"agrupar documentos"}""");

        var matches = outcome.Data!["matches"]!.AsArray().Select(static item => item!.GetValue<string>()).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(matches[0], Is.EqualTo("$group: Agrupa documentos (estágio)"));
            Assert.That(matches, Has.Count.LessThanOrEqualTo(LocalAgentMongoReference.MaximumMatches));
        });
    }

    [Test]
    public void MongoReferenceWithoutNameOrQuerySaysWhatToSend()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.MongoReference, "{}");

        Assert.That((outcome.ErrorCode, outcome.Hint), Is.EqualTo((AgentToolValidation.InvalidArguments,
            "Informe name (ex.: $lookup) ou query (ex.: agrupar por mês).")));
    }

    [TestCase("{ \\$match: { ${1} } }", "{ $match: { … } }")]
    [TestCase("${1:campo}: { \\$in: [${2}] }", "campo: { $in: […] }")]
    [TestCase("${1|asc,desc|} $0", "asc …")]
    public void SnippetsBecomeTheTextTheyInsert(string snippet, string plain) =>
        Assert.That(LocalAgentMongoReference.Plain(snippet), Is.EqualTo(plain));
}
