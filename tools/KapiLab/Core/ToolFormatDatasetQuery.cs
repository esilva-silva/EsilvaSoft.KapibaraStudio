using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDataset;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetMetadata;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The kapibara-tools-v2 examples of package 4: validate_query over the synthetic cached schema (a mistyped field or
/// operator fixed from the issue's <c>fix</c>, a query right at the first try, and a check without the schema consent),
/// and mongo_reference by name, by description and with a wrong name recovered from its candidates. They run through
/// the same composition as the metadata examples.
/// </summary>
internal static class ToolFormatDatasetQuery
{
    private const string WrongGroup = """db.pedidos.aggregate([{ $group: { _id: "$entrega.cidde", total: { $sum: "$total" } } }, { $sort: { total: -1 } }])""";
    private const string RightGroup = """db.pedidos.aggregate([{ $group: { _id: "$entrega.cidade", total: { $sum: "$total" } } }, { $sort: { total: -1 } }])""";
    private const string WrongRegex = """db.produtos.find({ nome: { $regexp: "^Café" } })""";
    private const string RightRegex = """db.produtos.find({ nome: { $regex: "^Café" } })""";
    private const string LowStock = """db.produtos.find({ ativo: true, estoque: { $lt: 10 } })""";
    private const string Unchecked = """db.produtos.find({ categria: "bebidas" })""";

    internal static void Query(ToolFormatDatasetContext context)
    {
        Metadata(context, new("validar-corrigir-campo", "pedidos", "Monte uma consulta com o total vendido por cidade de entrega.",
            [new(AgentToolCatalogV2.ValidateQuery, Code(WrongGroup)), new(AgentToolCatalogV2.ValidateQuery, Code(RightGroup))],
            messages => Fixed(messages, "$entrega.cidde", "$entrega.cidade", RightGroup)));
        Metadata(context, new("validar-corrigir-operador", "produtos", "Liste os produtos cujo nome começa com Café.",
            [new(AgentToolCatalogV2.ValidateQuery, Code(WrongRegex)), new(AgentToolCatalogV2.ValidateQuery, Code(RightRegex))],
            messages => Fixed(messages, "$regexp", "$regex", RightRegex)));
        Metadata(context, new("validar-ok", "produtos", "Quais produtos ativos têm estoque abaixo de 10? Quero a consulta.",
            [new(AgentToolCatalogV2.ValidateQuery, Code(LowStock))],
            messages => Valid(messages[^1]) ? new($"```js\n{LowStock}\n```\nConferi a consulta com validate_query e não há problemas.", Contains("$lt")) : null));
        Metadata(context, new("validar-sem-schema", "produtos", $"Esta consulta está certa? {Unchecked}",
            [new(AgentToolCatalogV2.ValidateQuery, Code(Unchecked))],
            messages => Valid(messages[^1]) && Data(messages[^1])?["fieldsReason"]?.GetValue<string>() == "SchemaConsentOff"
                ? new("A sintaxe e os operadores estão certos, mas não pude conferir os campos: o envio de schema está desligado. " +
                      "Confira se o campo categria existe; talvez seja categoria.", All(["campos", "categoria"]))
                : null, Schema: false));

        Metadata(context, new("referencia-nome", "pedidos", "Para que serve o $lookup e o que ele recebe?",
            [new(AgentToolCatalogV2.MongoReference, """{"name":"$lookup"}""")], Reference));
        Metadata(context, new("referencia-busca", "pedidos", "Qual estágio uso para agrupar documentos?",
            [new(AgentToolCatalogV2.MongoReference, """{"query":"agrupar documentos"}""")],
            messages => Strings(Data(messages[^1])?["matches"]) is [var first, ..] && first.StartsWith("$group:", StringComparison.Ordinal)
                ? new("Use o estágio $group: ele agrupa documentos pelo _id que você define, com acumuladores como $sum.", Contains("$group"))
                : null));
        Metadata(context, new("referencia-errada", "produtos", "Como uso o $regexp num filtro?",
            [new(AgentToolCatalogV2.MongoReference, """{"name":"$regexp"}"""), new(AgentToolCatalogV2.MongoReference, """{"name":"$regex"}""")],
            messages => Error(messages[0]) == LocalAgentToolsV2.UnknownName && Data(messages[^1]) is { } data
                ? new($"$regexp não existe; o operador é $regex ({data["entries"]![0]!["detail"]!.GetValue<string>().ToLowerInvariant()}). " +
                      "Exemplo: db.produtos.find({ nome: { $regex: \"^Café\" } }).", Contains("$regex"))
                : null));
    }

    // As a model writes the call: quotes escaped as \" and accents as they are, never \u0022.
    internal static string Code(string code) => new JsonObject { ["code"] = code }.ToJsonString(Relaxed);

    internal static readonly JsonSerializerOptions Relaxed = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static bool Valid(JsonObject message) => Data(message)?["valid"]?.GetValue<bool>() == true;

    // The first check finds the mistake and its fix; the second, with the fix applied, finds nothing.
    internal static ToolFormatDatasetAnswer? Fixed(IReadOnlyList<JsonObject> messages, string wrong, string fix, string code)
    {
        var issue = (Data(messages[0])?["issues"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault();
        if (issue?["msg"]?.GetValue<string>() != wrong || issue["fix"]?.GetValue<string>() != fix || !Valid(messages[^1])) return null;
        return new($"```js\n{code}\n```\nCorrigi {wrong} para {fix}; a consulta passou no validate_query.", Contains(fix));
    }

    private static ToolFormatDatasetAnswer? Reference(IReadOnlyList<JsonObject> messages)
    {
        if (Data(messages[^1]) is not { } data || data["entries"]?[0] is not JsonObject entry) return null;
        var keys = Strings(entry["keys"]);
        var example = data["example"]?.GetValue<string>();
        return new($"$lookup é um estágio que relaciona outra coleção. Recebe {Join(keys)}." +
            (example is null ? "" : $" Exemplo: {example}"), All(["from", "localField", "foreignField", "as"]));
    }
}
