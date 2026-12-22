using System.Globalization;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDataset;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The kapibara-tools-v2 results examples that only exist in the v2 catalog: summarize_results to learn the fields of a
/// captured execution, get_results with fields (and a wrong path recovered from its candidates) and get_diagnostics with
/// the log tail. They run through the same composition as the other query examples (<see cref="Run"/>).
/// </summary>
internal static class ToolFormatDatasetResults
{
    internal static void ResultsV2(ToolFormatDatasetContext context)
    {
        Summary(context);
        Projection(context);
        LogTail(context);
    }

    // The fields that only part of the documents have, read from the summary (paths, types and frequencies, no values).
    private static void Summary(ToolFormatDatasetContext context)
    {
        var documents = context.Documents("pedidos").Take(10).ToList();
        Example(context, "pedidos", "db.pedidos.find({}).sort({ _id: 1 }).limit(10)",
            new("resumo-opcionais", "Quais campos aparecem só em parte dos pedidos?", visible =>
            {
                if (visible.Data?["fields"] is not JsonArray fields) return null;
                var optional = fields.Select(item => item!.GetValue<string>())
                    .Where(field => field.Contains('?', StringComparison.Ordinal) && !field.Contains('.', StringComparison.Ordinal) &&
                        !field.Contains('[', StringComparison.Ordinal))
                    .Select(field => (Path: field[..field.IndexOf(':', StringComparison.Ordinal)], Share: field[(field.LastIndexOf(' ') + 1)..]))
                    .ToList();
                return optional.Count == 0
                    ? new("Todos os campos de primeiro nível aparecem em todos os pedidos.", Any("todos"))
                    : new($"Aparecem só em parte dos pedidos: {Join([.. optional.Select(item => $"{item.Path} ({item.Share})")])}.",
                        All([.. optional.Select(item => item.Path)]));
            }), documents, [new("{}", AgentToolCatalogV2.SummarizeResults)], AgentToolCatalogV2.SummarizeResults);

        Example(context, "pedidos", "db.pedidos.find({}).sort({ _id: 1 }).limit(10)",
            new("resumo-tipo", "De que tipo é o total dos pedidos?", visible =>
            {
                var total = (visible.Data?["fields"] as JsonArray)?.Select(item => item!.GetValue<string>())
                    .FirstOrDefault(field => field.StartsWith("total:", StringComparison.Ordinal));
                if (total is null) return null;
                var types = total["total:".Length..total.IndexOf(' ', StringComparison.Ordinal)].TrimEnd('?').Split('|');
                return new(types.Length == 1 ? $"total é {types[0]} em todos os pedidos." : $"total mistura tipos: {Join([.. types])}.",
                    All(types));
            }), documents, [new("{}", AgentToolCatalogV2.SummarizeResults)], AgentToolCatalogV2.SummarizeResults);
    }

    // fields keeps only the paths asked for, so the 50 products fit in one message; a wrong path comes back with candidates.
    private static void Projection(ToolFormatDatasetContext context)
    {
        var documents = context.Documents("produtos").Take(50).ToList();
        const string query = "db.produtos.find({}).sort({ _id: 1 }).limit(50)";
        Example(context, "produtos", query, new("estoque-total-fields", "Qual é o estoque total dos 50 produtos?", visible =>
        {
            if (visible.Count != documents.Count || visible.Cut) return null;
            var total = visible.Documents.Sum(document => document["estoque"].AsInt32);
            return new($"O estoque total dos 50 produtos é {total} unidades.", Number(total));
        }), documents, [new("""{"fields":["estoque"],"limit":50}""")]);

        var five = documents.Take(5).ToList();
        Example(context, "produtos", "db.produtos.find({}).sort({ _id: 1 }).limit(5)", new("fields-errado", "Qual é o preço de cada produto?",
            visible =>
            {
                if (visible.Count != five.Count) return null;
                var prices = visible.Documents.Select(document =>
                    $"{document["sku"].AsString}: R$ {Decimal(document["preco"].AsDecimal128.ToString())}").ToList();
                return new(Join(prices) + ".", All([.. visible.Documents.Select(document => document["sku"].AsString)]));
            }), five, [new("""{"fields":["sku","preço"]}"""), new("""{"fields":["sku","preco"]}""")]);
    }

    // A script that failed halfway: the first error line and the last log lines say where it stopped.
    private static void LogTail(ToolFormatDatasetContext context)
    {
        var messages = string.Join('\n', Enumerable.Range(1, 40).Select(batch =>
            string.Create(CultureInfo.InvariantCulture, $"lote {batch}: 25 produtos atualizados")));
        var execution = new AgentQueryExecutionSnapshot(Id("falha-lote"), "kapi-sim-tab", CapturedAt, "Failed", "11000",
            messages + "\nlote 41: falhou",
            "E11000 duplicate key error collection: kapi_sim.produtos index: sku_1 dup key: { sku: \"SKU-1007\" }\n    at bulkWrite",
            TimeSpan.FromMilliseconds(950), [Origin(context, "produtos")], []);
        Run(context, "produtos", "o script de atualização em lotes", Diagnostics,
            new("diagnostico-lote", "Em que lote o script parou e por quê?", visible => visible.Data?["tail"] is JsonArray
                ? new("Parou no lote 41: o SKU-1007 ficou duplicado no índice único sku_1 (erro E11000). Os lotes 1 a 40 foram atualizados.",
                    All(["41", "SKU-1007"]))
                : null), execution, [new("{}")], 0);
    }
}
