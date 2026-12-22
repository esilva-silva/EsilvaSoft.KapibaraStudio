using System.Globalization;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using MongoDB.Bson;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDataset;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetFiles;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetMetadata;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetQuery;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// Examples over the generic kapi-sim domains (store, logistics and iot: one collection <c>items</c> with code, category,
/// quantity, active and details.label/score). They repeat the main tasks with other database, collection and field names,
/// so the model does not tie the tools to the catalog domain. The held-out domain (<see cref="HeldOutDomain"/>) goes whole
/// to the evaluation split.
/// </summary>
internal static class ToolFormatDatasetDomains
{
    /// <summary>The generic domains, in the order their examples are generated.</summary>
    internal static readonly IReadOnlyList<string> ExtraDomains =
    [
        "tools/KapiLab/Fixtures/kapi-sim/domains/store.json",
        "tools/KapiLab/Fixtures/kapi-sim/domains/logistics.json",
        "tools/KapiLab/Fixtures/kapi-sim/domains/iot.json",
    ];

    /// <summary>The domain no training example comes from: every example of it is in the evaluation split.</summary>
    internal const string HeldOutDomain = "kapi_sim_iot";

    /// <summary>The main domain and, for the default one, the generic domains; a custom domain comes alone.</summary>
    internal static (KapiSimDomain Main, IReadOnlyList<KapiSimDomain> Extra) ReadDomains(string root, string? mainPath)
    {
        var main = KapiSimFixture.ReadDomains(root, [mainPath ?? DefaultDomain]).Single();
        var extra = mainPath is null || mainPath == DefaultDomain ? KapiSimFixture.ReadDomains(root, ExtraDomains) : [];
        return (main, extra);
    }

    internal static string DomainPrefix(KapiSimDomain domain) => domain.Database.Replace("kapi_sim_", "", StringComparison.Ordinal) + "-";

    // What one document of the domain is called in the questions.
    private static string Noun(KapiSimDomain domain) => domain.Database switch
    {
        "kapi_sim_logistics" => "pacote",
        "kapi_sim_iot" => "sensor",
        _ => "item",
    };

    private static string Plural(string noun) => noun switch { "item" => "itens", "sensor" => "sensores", _ => noun + "s" };

    internal static void Generic(ToolFormatDatasetContext context)
    {
        foreach (var collection in context.Domain.Collections.Select(item => item.Name)) GenericResults(context, collection);
        GenericMetadata(context);
        GenericExecution(context);
        GenericQuery(context);
        GenericFiles(context);
    }

    private static ToolFormatDatasetSlice SliceOf(KapiSimDomain domain) => domain.Database switch
    {
        HeldOutDomain => new("{ active: 1, _id: -1 }", 27, items => items.OrderBy(item => item["active"].AsBoolean)
            .ThenByDescending(item => item["_id"].ToInt32())),
        "kapi_sim_logistics" => new("{ category: -1, _id: 1 }", 36, items => items
            .OrderByDescending(item => item["category"].AsString, StringComparer.Ordinal).ThenBy(item => item["_id"].ToInt32())),
        _ => new("{ category: 1, _id: 1 }", 36, items => items.OrderBy(item => item["category"].AsString, StringComparer.Ordinal)
            .ThenBy(item => item["_id"].ToInt32())),
    };

    private static void GenericResults(ToolFormatDatasetContext context, string collection)
    {
        var noun = Noun(context.Domain);
        var slice = SliceOf(context.Domain);
        var all = slice.Order(context.Documents(collection)).Take(slice.Maximum).ToList();
        foreach (var volume in Volumes.Select(volume => Math.Min(volume, all.Count)).Distinct())
        {
            List<BsonDocument> documents = volume == 0 ? [] : [.. all.Take(volume)];
            var query = volume == 0
                ? $"db.{collection}.find({{ category: \"grupo-9\" }})"
                : $"db.{collection}.find({{}}).sort({slice.Sort}).limit({volume})";
            var call = volume <= 20 ? new ToolFormatDatasetCall("{}") : new ToolFormatDatasetCall($"{{\"limit\":{volume}}}");
            foreach (var task in GenericTasks(documents, noun))
                Example(context, collection, query, task, documents, [call]);
        }
    }

    private static IEnumerable<ToolFormatDatasetTask> GenericTasks(List<BsonDocument> documents, string noun)
    {
        var plural = Plural(noun);
        yield return new("contagem", "Quantos documentos a consulta retornou?", visible =>
            visible.Count == 0 ? new("Nenhum: a consulta não retornou documentos.", Empty)
            : visible.Cut ? new($"Vieram {visible.Count} documentos nesta resposta, mas ela foi cortada: há mais resultados.", Number(visible.Count))
            : new(visible.Count == 1 ? "1 documento." : $"{visible.Count} documentos.", Number(visible.Count)));
        yield return new("maior-quantidade", $"Qual {noun} tem a maior quantidade?", visible =>
        {
            if (visible.Count == 0) return new("A consulta não retornou documentos, então não há quantidade para comparar.", Empty);
            var top = visible.Documents.MaxBy(document => document["quantity"].ToInt32())!;
            return new(visible.Partial($"A maior quantidade é do {top["code"].AsString}, com {top["quantity"].ToInt32()}."),
                Contains(top["code"].AsString));
        });
        yield return new("ativos", $"Quantos {plural} estão ativos?", visible =>
        {
            if (visible.Count < 2) return null;
            var active = visible.Documents.Count(document => document["active"].AsBoolean);
            return new(visible.Partial(active == 0 ? $"Nenhum {noun} está ativo." : active == 1 ? $"1 {noun} ativo." : $"{active} {plural} ativos."),
                active == 0 ? Any("nenhum", "zero") : Number(active));
        });
        if (documents.Count >= 3)
        {
            var category = documents.GroupBy(document => document["category"].AsString).OrderByDescending(group => group.Count()).First().Key;
            yield return new("quantidade-categoria", $"Qual a quantidade total da categoria {category}?", visible =>
            {
                var rows = visible.Documents.Where(document => document["category"].AsString == category).ToList();
                var total = rows.Sum(document => document["quantity"].ToInt32());
                return new(visible.Partial($"A quantidade total de {category} é {total}, em {rows.Count} {(rows.Count == 1 ? noun : plural)}."), Number(total));
            });
        }
        if (documents.Count >= 1)
        {
            var code = documents[documents.Count / 2]["code"].AsString;
            yield return new("score", $"Qual é o score do {code}?", visible => FindCode(visible, code) is { } document
                ? new($"O score do {code} é {Decimal(document["details"]["score"].ToDouble().ToString("0.0", CultureInfo.InvariantCulture))} (details.score).",
                    Number(document["details"]["score"].ToDouble().ToString("0.0", CultureInfo.InvariantCulture)))
                : new($"O {code} não está entre os {visible.Count} documentos que li, então não vejo o score dele.", Contains("não está")),
                visible => FindCode(visible, code) is null);
        }
        yield return new("campo-ausente", $"Qual é o preço de cada {noun}?", visible => visible.Count == 0 ? null :
            new("Os documentos não têm um campo de preço, então não dá para responder com este resultado.",
                Any("não têm", "não tem", "nenhum", "nenhuma")));
    }

    private static BsonDocument? FindCode(ToolFormatDatasetVisible visible, string code) =>
        visible.Documents.FirstOrDefault(document => document["code"].AsString == code);

    private static void GenericMetadata(ToolFormatDatasetContext context)
    {
        var collection = context.Domain.Collections[0].Name;
        var noun = Noun(context.Domain);
        var plural = Plural(noun);
        Metadata(context, new("campos", collection, "Quais campos esta coleção tem e de que tipo?",
            [new(AgentToolCatalogV2.DescribeTarget, "{}")], Fields));
        Metadata(context, new("indices", collection, "Que índices esta coleção tem?", [new(AgentToolCatalogV2.GetIndexesV2, "{}")], Indexes));
        Metadata(context, new("tipo-campo", collection, "De que tipo são quantity e details.score?",
            [new(AgentToolCatalogV2.DescribeTarget, "{}")], messages => TypesOf(messages, "quantity", "details.score")));
        Metadata(context, new("buscar-campo", collection, $"Qual campo guarda o rótulo do {noun}?",
            [new(AgentToolCatalogV2.FindFields, "{\"query\":\"label\"}")], messages => Found(messages, "details.label", "É o campo ")));
        Metadata(context, new("campo-inexistente", collection, $"Há algum campo de preço nos {plural}?",
            [new(AgentToolCatalogV2.FindFields, "{\"query\":\"preco\"}")], messages => Error(messages) == LocalAgentToolsV2.UnknownField
                ? new($"Não há campo de preço em {collection}: nenhum caminho do schema contém esse nome.", Any("não há", "não existe", "nenhum"))
                : null));
        Metadata(context, new("colecoes", collection, "Quais coleções existem neste banco?",
            [new(AgentToolCatalogV2.ListNames, "{}")], messages => Names(messages, "Este banco tem as coleções")));
        Metadata(context, new("indice-unico", collection, "Qual índice impede code repetido?",
            [new(AgentToolCatalogV2.GetIndexesV2, "{}")], messages => Data(messages[^1]) is { } data &&
                Strings(data["indexes"]).FirstOrDefault(index => index.Contains(" unique", StringComparison.Ordinal)) is { } unique
                    ? new($"O índice {Humanize(unique)}: ele impede code repetido.", Contains(IndexName(unique)))
                    : null));
    }

    private static void GenericExecution(ToolFormatDatasetContext context)
    {
        var collection = context.Domain.Collections[0].Name;
        var (wrong, right) = context.Domain.Database switch
        {
            HeldOutDomain => ("$gtee", "$gte"),
            "kapi_sim_logistics" => ("$ltt", "$lt"),
            _ => ("$nee", "$ne"),
        };
        var execution = new AgentQueryExecutionSnapshot(Id(context.Prefix + "falha"), "kapi-sim-tab", CapturedAt, "Failed", "2", "",
            "unknown operator: " + wrong, TimeSpan.FromMilliseconds(8), [Origin(context, collection)], []);
        Run(context, collection, $"db.{collection}.find({{ quantity: {{ {wrong}: 50 }} }})", Diagnostics,
            new("diagnostico", "Por que minha consulta falhou?", _ => new(
                $"O servidor não reconhece o operador {wrong} (erro 2). Use {right}: db.{collection}.find({{ quantity: {{ {right}: 50 }} }}).",
                Any(right + ":", "\"" + right + "\"", "`" + right + "`", right + " "))), execution, [new("{}")], 0);

        var slice = SliceOf(context.Domain);
        var documents = slice.Order(context.Documents(collection)).Take(10).ToList();
        Example(context, collection, $"db.{collection}.find({{}}).sort({slice.Sort}).limit(10)",
            new("resumo-tipo", "De que tipo é details.score no resultado?", visible =>
                (visible.Data?["fields"] as JsonArray)?.Select(item => item!.GetValue<string>())
                    .Any(field => field.StartsWith("details.score:double", StringComparison.Ordinal)) == true
                        ? new("details.score é double.", Contains("double")) : null),
            documents, [new("{}", AgentToolCatalogV2.SummarizeResults)], AgentToolCatalogV2.SummarizeResults);
    }

    private static void GenericQuery(ToolFormatDatasetContext context)
    {
        var collection = context.Domain.Collections[0].Name;
        var noun = Noun(context.Domain);
        var plural = Plural(noun);
        var right = $"db.{collection}.find({{ active: true }}).sort({{ quantity: -1 }})";
        var wrong = right.Replace("quantity", "quantiy", StringComparison.Ordinal);
        Metadata(context, new("validar-corrigir-campo", collection, $"Monte uma consulta com os {plural} ativos, da maior para a menor quantidade.",
            [new(AgentToolCatalogV2.ValidateQuery, Code(wrong)), new(AgentToolCatalogV2.ValidateQuery, Code(right))],
            messages => Fixed(messages, "quantiy", "quantity", right)));
        var stage = context.Domain.Database switch { HeldOutDomain => "$limit", "kapi_sim_logistics" => "$match", _ => "$sort" };
        Metadata(context, new("referencia-nome", collection, $"Para que serve o {stage}?",
            [new(AgentToolCatalogV2.MongoReference, new JsonObject { ["name"] = stage }.ToJsonString(Relaxed))],
            messages => (Data(messages[^1])?["entries"] as JsonArray)?.OfType<JsonObject>()
                .Select(entry => entry["detail"]?.GetValue<string>()).FirstOrDefault(detail => !string.IsNullOrEmpty(detail)) is { } detail
                    ? new($"{stage}: {detail.TrimEnd('.')}.", Contains(detail.Split(' ')[0])) : null));
    }

    private static void GenericFiles(ToolFormatDatasetContext context)
    {
        var collection = context.Domain.Collections[0].Name;
        var noun = Noun(context.Domain);
        var plural = Plural(noun);
        var (path, from, to) = context.Domain.Database switch
        {
            HeldOutDomain => ("consultas/leituras.js", 40, 15),
            "kapi_sim_logistics" => ("scripts/expedicao.js", 25, 50),
            _ => ("scripts/vitrine.js", 12, 30),
        };
        var find = $"db.{collection}.find({{ active: true }})";
        var script = $"// {plural} ativos\n{find}\n  .sort({{ quantity: -1 }})\n  .limit({from})\n";
        ToolFormatWorkspace Folder(string? buffer = null) =>
            new(new Dictionary<string, string>(StringComparer.Ordinal) { [path] = script }, buffer);

        File(context, new("ler-e-editar", collection, $"No {path}, troque o limite para {to}.",
            [new(AgentToolCatalogV2.ReadFile, Path(path)), new(ProposeFileEdit, Edit(path, $"  .limit({from})", $"  .limit({to})"))],
            messages => Lines(messages[0]).Contains($"  .limit({from})") && Registered(messages[^1])
                ? new($"Propus em {path} trocar .limit({from}) por .limit({to}). Revise a proposta antes de aplicar.", Contains($"limit({to})"))
                : null), Folder());
        File(context, new("aba-sem-target", collection, "Ordene esta consulta por quantidade, da maior para a menor.",
            [new(ProposeFileEdit, Edit(null, find, find + ".sort({ quantity: -1 })"))],
            messages => Registered(messages[^1])
                ? new("Propus na aba a ordenação por quantity decrescente. Revise a proposta antes de aplicar.", Contains("quantity")) : null),
            Folder(find + "\n"));
        File(context, new("trecho-errado", collection, $"Mostre só {to} {plural}.",
            [new(ProposeFileEdit, Edit(null, $".limit( {from} )", $".limit({to})")),
             new(ProposeFileEdit, Edit(null, $"  .limit({from})", $"  .limit({to})"))],
            messages => Error(messages[0]) == ProposalErrors.EditNotApplicable &&
                        Strings(messages[0]["error"]?["candidates"]) is [var candidate] && candidate == $"  .limit({from})" && Registered(messages[^1])
                ? new($"Propus trocar .limit({from}) por .limit({to}). Revise a proposta antes de aplicar.", Contains($"limit({to})")) : null),
            Folder(script));
        var created = $"scripts/{plural}-por-categoria.js";
        File(context, new("criar-arquivo", collection, $"Crie {created} com um aggregate que conte {plural} por categoria.",
            [new(CreateWorkspaceFile, new JsonObject
            {
                ["path"] = created,
                ["content"] = $"db.{collection}.aggregate([{{ $group: {{ _id: \"$category\", total: {{ $sum: 1 }} }} }}])\n",
            }.ToJsonString(Relaxed))],
            messages => Data(messages[^1])?["status"]?.GetValue<string>() == "created"
                ? new($"Criei {created} com o aggregate que agrupa por category e conta os {plural}.", Contains(created)) : null), Folder());
    }
}
