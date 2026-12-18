using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>validate_query's local check: syntax, catalogued names, field paths in pipeline scope and pipeline structure.</summary>
[TestFixture]
public sealed class LocalAgentQueryValidatorTests
{
    private static readonly string[] OperatorOnly = ["UnknownOperator"];
    private static readonly CollectionSchema Orders = new SchemaBuilder().AddDocuments(
    [
        """{"_id":1,"status":"pago","total":10.5,"cliente":{"nome":"Ana","email":"ana@example.com"},"itens":[{"sku":"S-1","qtd":1}],"criadoEm":{"$date":"2026-01-02T00:00:00Z"}}""",
        """{"_id":2,"status":"novo","total":7,"cliente":{"nome":"Bia","email":"bia@example.com"},"itens":[]}""",
    ]).Build();

    private static string Issues(string code, CollectionSchema? schema = null) =>
        string.Join(" | ", LocalAgentQueryValidator.Validate(code, schema ?? Orders)
            .Select(issue => $"{LocalAgentQueryValidator.At(code, issue.Position)} {issue.Kind} {issue.Message}{(issue.Fix is null ? "" : " -> " + issue.Fix)}"));

    [Test]
    public void AMistypedFieldAndOperatorComeBackWithTheirFixes() =>
        Assert.That(Issues("db.pedidos.find({\n  \"cliente.emial\": \"a@b\",\n  status: { $regexp: \"^p\" } })"),
            Is.EqualTo("2:3 UnknownField cliente.emial -> cliente.email | 3:13 UnknownOperator $regexp -> $regex"));

    [Test]
    public void AValidAggregationHasNoIssues() =>
        Assert.That(Issues("""
            db.pedidos.aggregate([
              { $match: { status: "pago", "itens.sku": "S-1" } },
              { $unwind: "$itens" },
              { $group: { _id: "$cliente.email", total: { $sum: "$total" }, qtd: { $sum: "$itens.qtd" } } },
              { $sort: { total: -1, _id: 1 } }
            ])
            """), Is.Empty);

    [Test]
    public void FieldsCreatedByAStageAreTheOnlyOnesAfterIt() =>
        Assert.That(Issues("""db.pedidos.aggregate([{ $group: { _id: "$status", soma: { $sum: "$total" } } }, { $sort: { total: -1, som: 1 } }])"""),
            Is.EqualTo("1:92 UnknownField total | 1:103 UnknownField som -> soma"));

    [Test]
    public void FieldReferencesAreCheckedAgainstTheStageInput() =>
        Assert.That(Issues("""db.pedidos.aggregate([{ $unwind: "$iten" }, { $project: { nome: "$cliente.nome", x: "$clinte.email" } }])"""),
            Is.EqualTo("1:34 UnknownField $iten -> $itens | 1:85 UnknownField $clinte.email -> $cliente.email"));

    [Test]
    public void AStageNameOutsideTheCatalogIsAnUnknownStage() =>
        Assert.That(Issues("""db.pedidos.aggregate([{ $grup: { _id: "$status" } }])"""), Is.EqualTo("1:25 UnknownStage $grup -> $group"));

    [Test]
    public void PipelineStructureRules() =>
        Assert.That(Issues("""db.pedidos.aggregate([{ $out: "copia" }, { $match: { status: "pago" }, $sort: { total: 1 } }, { $group: { total: { $sum: 1 } } }, { $geoNear: {} }])"""),
            Is.EqualTo("1:25 StageOrder $out -> último estágio | 1:72 OneKeyPerStage $match e $sort no mesmo estágio -> um objeto por estágio | " +
                       "1:97 GroupWithoutId $group -> _id | 1:133 StageOrder $geoNear -> primeiro estágio"));

    [Test]
    public void SyntaxErrorsComeFromTheTolerantParser()
    {
        Assert.That(Issues("db.pedidos.find({ status: \"pago\" "), Does.Contain("MissingClose"));
        Assert.That(Issues("db.pedidos.find({ cliente.email: 1 })"), Is.EqualTo("1:19 UnquotedPath cliente.email -> \"cliente.email\""));
    }

    [Test]
    public void ExtendedJsonWrappersPointToTheShellConstructor() =>
        Assert.That(Issues("""db.pedidos.find({ _id: { $oid: "6650a0000000000000000001" } })"""),
            Is.EqualTo("1:26 ExtendedJson $oid -> ObjectId(\"...\")"));

    [Test]
    public void WithoutASchemaOnlyNamesAndStructureAreChecked()
    {
        var issues = LocalAgentQueryValidator.Validate("""db.pedidos.find({ qualquer: { $regexp: "x" } })""", null);

        Assert.That(issues.Select(static issue => issue.Kind), Is.EqualTo(OperatorOnly));
    }

    [Test]
    public void APipelineOrFilterAloneIsReadByItsShape()
    {
        Assert.That(Issues("""[{ $match: { statu: "pago" } }]"""), Is.EqualTo("1:14 UnknownField statu -> status"));
        Assert.That(Issues("""{ statu: "pago", total: { $gtt: 1 } }"""), Is.EqualTo("1:3 UnknownField statu -> status | 1:27 UnknownOperator $gtt -> $gt"));
    }

    [Test]
    public void FieldsOfAnotherCollectionAreNotChecked() =>
        Assert.That(Issues("""db.pedidos.aggregate([{ $lookup: { from: "clientes", pipeline: [{ $match: { cidade: "X" } }], as: "c" } }, { $match: { "c.cidade": "X" } }])"""),
            Is.Empty);

    [Test]
    public void TheTargetCollectionIsReadFromTheCode()
    {
        Assert.That(LocalAgentQueryValidator.Target("""db.getCollection("pedidos").find({})""", "loja"), Is.EqualTo(("loja", "pedidos")));
        Assert.That(LocalAgentQueryValidator.Target("""db.produtos.aggregate([])""", null), Is.EqualTo(((string?)null, "produtos")));
        Assert.That(LocalAgentQueryValidator.Target("""db.getSiblingDB("legado").eventos.find()""", "loja"), Is.EqualTo(("legado", "eventos")));
        Assert.That(LocalAgentQueryValidator.Target("""{ status: "pago" }""", "loja").Collection, Is.Null);
    }
}
