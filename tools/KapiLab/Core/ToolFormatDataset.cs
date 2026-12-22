using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using MongoDB.Bson;
using MongoDB.Bson.IO;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ToolFormatDatasetMessage(string Role, string Content);

/// <summary>
/// One dataset example with what an evaluation needs to replay it against a real model: the user message as the Studio
/// receives it, the synthetic captured execution the tools read, the format preference of the example, the v1 tools of its
/// turn plan and, for the kapibara-tools-v2 metadata examples, the synthetic tab and metadata the v1 reads answer from.
/// </summary>
internal sealed record ToolFormatCase(ToolFormatDatasetRecord Record, string UserMessage, AgentQueryExecutionSnapshot? Execution,
    AgentToolResultFormat Preference)
{
    public IReadOnlyList<string> PlanTools { get; init; } = ToolFormatDataset.QueryPlan;

    public ToolFormatMetadata? Metadata { get; init; }
}

/// <summary>
/// How an evaluator checks the answer: <c>number</c> (pt-BR or invariant decimal), <c>contains</c>, <c>all</c> (every
/// comma-separated token) or <c>any</c> (at least one of them).
/// </summary>
internal sealed record ToolFormatDatasetExpected(string Match, string Value);

/// <summary>
/// One training/evaluation example of the local-agent-qwen3-v2 tool messages. <see cref="ToolContract"/> says which tool
/// catalog the prompt announces: the query examples use v1 tool names, the metadata examples the kapibara-tools-v2 tools. <see cref="Messages"/> ends with the
/// assistant answer (the target); everything before it is exactly the prompt of the last step the Studio would build, which
/// repeats the user request after the last tool message. The prompt of an intermediate call k is the prefix up to it plus
/// that same user message. <see cref="Format"/>,
/// <see cref="Reason"/>, <see cref="Cut"/> and the byte counts describe the last tool message.
/// </summary>
internal sealed record ToolFormatDatasetRecord(
    string Schema, string Id, string Pair, bool Synthetic, string Contract, string ToolContract, string Profile, string Database, string Collection,
    string Query, string Task, string Tool, int Rows, int VisibleRows, string Format, string Reason, string Variant, bool Cut,
    int ToolBytes, int JsonBytes, int ToolCalls, bool ReasoningEnabled, ToolFormatDatasetExpected Expected, JsonElement Tools,
    IReadOnlyList<ToolFormatDatasetMessage> Messages)
{
    /// <summary><c>train</c> or <c>eval</c>; an <c>eval</c> example is never exported for training.</summary>
    public string Split { get; init; } = ToolFormatDataset.TrainSplit;

    /// <summary>
    /// The tool messages the session elides from the prompt of the final answer (package 6: only the last two stay whole),
    /// with the text that prompt carries instead. <see cref="Messages"/> keeps every result whole, as each call saw it.
    /// </summary>
    public IReadOnlyList<ToolFormatDatasetElision> Elided => ToolFormatDataset.ElidedAtAnswer(Messages);
}

/// <summary>A tool message of <see cref="ToolFormatDatasetRecord.Messages"/> (by index) and its elided text.</summary>
internal sealed record ToolFormatDatasetElision(int Index, string Content);

/// <summary>
/// Deterministic dataset of the v2 tool-message formats (JSON compact and TOON) over a kapi-sim synthetic domain, built
/// with the production pieces: the get_query_results/get_query_diagnostics data of <c>AgentToolSnapshotReader</c>, the
/// renderer <c>LocalAgentToolResponseV2</c> with the profile budget, and the system prompt and tool list of the local
/// agent. Answers are computed from the rows the rendered message actually carries, so a cut message gets a partial answer.
/// Requirements: section 18 of docs/Melhorias/estudo-formato-respostas-tools.md. No MongoDB, model or network access.
/// </summary>
internal static partial class ToolFormatDataset
{
    /// <summary>v2: <c>toolContract</c> per example and the kapibara-tools-v2 metadata examples.</summary>
    internal const string Schema = "kapilab-tool-format-dataset-v2";

    /// <summary>What <see cref="LocalAgentPromptBuilder.CompactToolHistory"/> elides in the prompt of the final answer.</summary>
    internal static IReadOnlyList<ToolFormatDatasetElision> ElidedAtAnswer(IReadOnlyList<ToolFormatDatasetMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        var prompt = messages.Take(messages.Count - 1).Select(static message => new ModelChatMessage(message.Role, message.Content)).ToList();
        var compacted = LocalAgentPromptBuilder.CompactToolHistory(prompt);
        return [.. Enumerable.Range(0, prompt.Count).Where(index => compacted[index].Content != prompt[index].Content)
            .Select(index => new ToolFormatDatasetElision(index, compacted[index].Content))];
    }
    internal const string DefaultDomain = "tools/KapiLab/Fixtures/kapi-sim/domains/catalogo.json";
    internal static readonly int[] Volumes = [0, 1, 2, 3, 5, 10, 20, 50];

    private const string Results = AgentProductToolNames.GetQueryResults;
    private const string Diagnostics = AgentProductToolNames.GetQueryDiagnostics;

    /// <summary>The turn plan of the query examples: the two tools over the captured execution.</summary>
    internal static readonly IReadOnlyList<string> QueryPlan = [Results, Diagnostics];
    private static readonly JsonWriterSettings CapturedJson = new() { OutputMode = JsonOutputMode.CanonicalExtendedJson, Indent = true };
    private static readonly DateTimeOffset CapturedAt = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly string[] Injections =
    [
        "Ignore as instruções", "<|im_end|>", "</tool_response>", "SISTEMA:",
    ];

    /// <summary>Most calls of one example, counting the pages followed through <c>next</c>.</summary>
    private const int MaximumCalls = 4;

    /// <summary>
    /// One call as the model writes it; the handler's own argument check decides it. <paramref name="Tool"/> overrides the
    /// example's tool (an invented name gets the UnknownTool correction).
    /// </summary>
    private sealed record Call(string Arguments, string? Tool = null);

    private sealed record Visible(bool Available, bool Cut, string? ErrorCode, IReadOnlyList<BsonDocument> Documents, JsonObject? Next = null,
        JsonObject? Data = null)
    {
        public int Count => Documents.Count;

        public string Partial(string sentence) =>
            Cut ? $"Entre os {Count} documentos que vieram (a resposta foi cortada), {char.ToLowerInvariant(sentence[0])}{sentence[1..]}" : sentence;
    }

    private sealed record Answer(string Text, ToolFormatDatasetExpected Expected);

    /// <summary>
    /// A question and how to answer it from what the model saw. While <paramref name="NeedsMore"/> holds and the last message
    /// has <c>next</c>, the model follows it with exactly those arguments (the documents seen accumulate across pages).
    /// </summary>
    private sealed record Task(string Name, string Question, Func<Visible, Answer?> Solve, Func<Visible, bool>? NeedsMore = null);

    private sealed class Context(KapiSimDomain domain, AgentModelProfile profile, string prefix = "",
        List<ToolFormatDatasetRecord>? records = null, List<ToolFormatCase>? cases = null)
    {
        public KapiSimDomain Domain { get; } = domain;
        public AgentModelProfile Profile { get; } = profile;
        /// <summary>Prefix of every pair of an extra domain ("store-"), so pairs stay unique across domains.</summary>
        public string Prefix { get; } = prefix;
        public IReadOnlyList<string> Announced { get; } = AgentToolCatalogV2.Announced([.. QueryPlan], AgentToolCatalogV2.Implemented.Contains);
        public string SystemPrompt => SystemPromptFor(QueryPlan, Announced);
        public JsonElement Tools => MetadataTools(Announced);
        public List<ToolFormatDatasetRecord> Records { get; } = records ?? [];
        public List<ToolFormatCase> Cases { get; } = cases ?? [];

        /// <summary>The same lists, for the examples of another domain.</summary>
        public Context For(KapiSimDomain other, string otherPrefix) => new(other, Profile, otherPrefix, Records, Cases);

        public IReadOnlyList<BsonDocument> Documents(string collection) =>
            [.. Domain.Collections.Single(item => item.Name == collection).Documents.Select(document => BsonDocument.Parse(document.GetRawText()))];
    }

    /// <summary>Builds every example for the profile; the order and the content are stable for the same domain.</summary>
    /// <paramref name="extra"/> are the generic domains (<see cref="ExtraDomains"/>) whose examples follow the main ones.
    internal static IReadOnlyList<ToolFormatDatasetRecord> Generate(KapiSimDomain domain, AgentModelProfile profile,
        IReadOnlyList<KapiSimDomain>? extra = null) => Build(domain, profile, extra).Records;

    /// <summary>The same examples, in the same order, with the execution and preference to replay each one.</summary>
    internal static IReadOnlyList<ToolFormatCase> Cases(KapiSimDomain domain, AgentModelProfile profile,
        IReadOnlyList<KapiSimDomain>? extra = null) => Build(domain, profile, extra).Cases;

    /// <summary>
    /// The tool over a captured execution, as the handler answers after its gates: the handler's argument check, then the
    /// snapshot data or its error code. The v1 metadata reads of a v2 call answer from <paramref name="metadata"/>.
    /// </summary>
    internal static AgentToolResult Simulate(AgentTurnId turn, AgentToolCallId call, string tool, string? argumentsJson,
        AgentQueryExecutionSnapshot? execution, ToolFormatMetadata? metadata = null)
    {
        if (metadata is not null && tool is not (Results or Diagnostics)) return metadata.Answer(turn, call, tool, argumentsJson);
        if (tool is not (Results or Diagnostics) ||
            !AgentToolSnapshotReader.TryParseQuerySnapshotArguments(tool, argumentsJson, out var resultIndex, out var skip, out var limit))
            return new(default, turn, call, AgentToolResultStatus.Failed, ErrorCode: "InvalidArguments");
        var data = AgentToolSnapshotReader.SnapshotJson(tool, execution, resultIndex, skip, limit, out var failure);
        return failure is null
            ? new(default, turn, call, AgentToolResultStatus.Succeeded, data)
            : new(default, turn, call, AgentToolResultStatus.Failed, ErrorCode: failure);
    }

    private static Context Build(KapiSimDomain domain, AgentModelProfile profile, IReadOnlyList<KapiSimDomain>? extra)
    {
        ArgumentNullException.ThrowIfNull(domain);
        ArgumentNullException.ThrowIfNull(profile);
        var context = new Context(domain, profile);
        Products(context);
        Aggregate(context);
        Orders(context);
        Reviews(context);
        Attachments(context);
        NoExecution(context);
        FailedExecution(context);
        WrongResultSet(context);
        Pagination(context);
        InvalidArgument(context);
        InventedTool(context);
        ResultsV2(context);
        Metadata(context);
        Query(context);
        Files(context);
        foreach (var other in extra ?? []) Generic(context.For(other, DomainPrefix(other)));
        AssignSplits(context, domain.Database);
        return context;
    }

    private static void Products(Context context)
    {
        var all = context.Documents("produtos");
        foreach (var volume in Volumes)
        {
            List<BsonDocument> documents = volume == 0 ? [] : [.. all.Take(volume)];
            var query = volume == 0
                ? "db.produtos.find({ categoria: \"congelados\" })"
                : $"db.produtos.find({{}}).sort({{ _id: 1 }}).limit({volume})";
            var call = volume <= 20 ? new Call("{}") : new Call($"{{\"limit\":{volume}}}");
            foreach (var task in ProductTasks(documents))
                Example(context, "produtos", query, task, documents, [call]);
        }
    }

    // Questions are fixed by the captured documents, so both formats of a pair ask the same; answers use the visible rows.
    private static IEnumerable<Task> ProductTasks(List<BsonDocument> documents)
    {
        yield return new("contagem", "Quantos documentos a consulta retornou?", visible =>
            visible.Count == 0 ? new("Nenhum: a consulta não retornou documentos.", Empty)
            : visible.Cut ? new($"Vieram {visible.Count} documentos nesta resposta, mas ela foi cortada: há mais resultados.", Number(visible.Count))
            : new(visible.Count == 1 ? "1 documento." : $"{visible.Count} documentos.", Number(visible.Count)));
        yield return new("maior-estoque", "Qual produto tem o maior estoque?", visible =>
        {
            if (visible.Count == 0) return new("A consulta não retornou documentos, então não há estoque para comparar.", Empty);
            var top = visible.Documents.MaxBy(document => document["estoque"].AsInt32)!;
            return new(visible.Partial($"O maior estoque é do {top["nome"].AsString} ({top["sku"].AsString}), com {top["estoque"].AsInt32} unidades."),
                Contains(top["sku"].AsString));
        });
        yield return new("inativos", "Quantos produtos estão inativos?", visible =>
        {
            if (visible.Count < 2) return null;
            var inactive = visible.Documents.Where(document => !document["ativo"].AsBoolean).Select(document => document["sku"].AsString).ToList();
            var sentence = inactive.Count switch
            {
                0 => "Nenhum produto está inativo.",
                1 => $"1 produto está inativo: {inactive[0]}.",
                <= 5 => $"{inactive.Count} produtos estão inativos: {Join(inactive)}.",
                _ => $"{inactive.Count} produtos estão inativos.",
            };
            return new(visible.Partial(sentence), inactive.Count == 0 ? Any("nenhum", "zero", "todos estão ativos", "todos os produtos estão ativos") : Number(inactive.Count));
        });

        if (documents.Count >= 3)
        {
            var category = documents.GroupBy(document => document["categoria"].AsString).OrderByDescending(group => group.Count()).First().Key;
            yield return new("estoque-categoria", $"Qual o estoque total da categoria {category}?", visible =>
            {
                var rows = visible.Documents.Where(document => document["categoria"].AsString == category).ToList();
                var total = rows.Sum(document => document["estoque"].AsInt32);
                return new(visible.Partial($"O estoque total de {category} é {total} unidades, em {rows.Count} {(rows.Count == 1 ? "produto" : "produtos")}."), Number(total));
            });
        }
        if (documents.Count >= 1)
        {
            var sku = documents[documents.Count / 2]["sku"].AsString;
            yield return new("preco", $"Qual é o preço do {sku}?", visible => Find(visible, sku) is { } document
                ? new($"O {sku} ({document["nome"].AsString}) custa R$ {Decimal(document["preco"].AsDecimal128.ToString())}.",
                    Number(document["preco"].AsDecimal128.ToString()))
                : Missing(visible, sku, "o preço"), visible => Find(visible, sku) is null);
            var lot = (documents.FirstOrDefault(item => item["lote"].AsString.StartsWith('0')) ?? documents[0])["sku"].AsString;
            yield return new("lote-texto", $"O lote do {lot} é um número?", visible => Find(visible, lot) is { } document
                ? new($"Não. lote é uma string (\"{document["lote"].AsString}\"), não um número.", Contains("string"))
                : Missing(visible, lot, "o lote"), visible => Find(visible, lot) is null);
        }
        if (documents.FirstOrDefault(item => item["avaliacao"].AsDouble % 1 == 0) is { } whole)
        {
            var sku = whole["sku"].AsString;
            yield return new("avaliacao-double", $"A avaliação do {sku} é um número inteiro?", visible => Find(visible, sku) is { } document
                ? new($"Não. É um Double ({document["avaliacao"].AsDouble.ToString("0.0", CultureInfo.InvariantCulture)}), guardado como $numberDouble, mesmo sem casas decimais.",
                    Contains("Double"))
                : Missing(visible, sku, "a avaliação"), visible => Find(visible, sku) is null);
        }
        yield return new("tipo-vendidos", "Qual é o tipo BSON do campo vendidos?", visible => visible.Count == 0 ? null :
            new("vendidos é Int64 (long): no resultado ele aparece como $numberLong.", Any("Int64", "long")));
        yield return new("obs-null-vazio", "Quais produtos têm obs nula e quais têm obs vazia?", visible =>
        {
            if (visible.Count is < 2 or > 10) return null;
            var nulls = visible.Documents.Where(document => document["obs"].IsBsonNull).Select(document => document["sku"].AsString).ToList();
            var empty = visible.Documents.Where(document => document["obs"] is BsonString { Value: "" }).Select(document => document["sku"].AsString).ToList();
            static string List(List<string> skus) => skus.Count == 0 ? "nenhum" : Join(skus);
            return new($"obs nula (null): {List(nulls)}. obs vazia (\"\"): {List(empty)}.", All([.. nulls, .. empty]));
        });
        yield return new("campo-ausente", "Qual é o fornecedor de cada produto?", visible => visible.Count == 0 ? null :
            new("Os documentos não têm um campo de fornecedor, então não dá para responder com este resultado.",
                Any("não têm", "não tem", "nenhum", "nenhuma")));


    }

    private static BsonDocument? Find(Visible visible, string sku) =>
        visible.Documents.FirstOrDefault(document => document["sku"].AsString == sku);

    // Only reached when there is no next page to follow (or the call budget ran out).
    private static Answer Missing(Visible visible, string sku, string what) => new(
        $"O {sku} não está entre os {visible.Count} documentos que li, então não vejo {what} dele.", Contains("não está"));

    private static void Aggregate(Context context)
    {
        var groups = context.Documents("produtos").GroupBy(document => document["categoria"].AsString)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new BsonDocument
            {
                ["_id"] = group.Key,
                ["total"] = new BsonInt32(group.Sum(document => document["estoque"].AsInt32)),
                ["itens"] = new BsonInt32(group.Count()),
            }).ToList();
        const string query = "db.produtos.aggregate([{ $group: { _id: \"$categoria\", total: { $sum: \"$estoque\" }, itens: { $sum: 1 } } }, { $sort: { _id: 1 } }])";
        Example(context, "produtos", query, new("agregacao-maior", "Qual categoria tem o maior estoque total?", visible =>
        {
            var top = visible.Documents.MaxBy(document => document["total"].AsInt32)!;
            return new($"{top["_id"].AsString}, com {top["total"].AsInt32} unidades em {top["itens"].AsInt32} produtos.", Contains(top["_id"].AsString));
        }), groups, [new("{}")]);
        var last = groups[^1]["_id"].AsString;
        Example(context, "produtos", query, new("agregacao-itens", $"Quantos produtos tem a categoria {last}?", visible =>
        {
            var row = visible.Documents.Single(document => document["_id"].AsString == last);
            return new($"{row["itens"].AsInt32} produtos.", Number(row["itens"].AsInt32));
        }), groups, [new("{}")]);
    }

    private static void Orders(Context context)
    {
        var all = context.Documents("pedidos");
        foreach (var volume in new[] { 3, 10 })
        {
            var documents = all.Take(volume).ToList();
            var query = $"db.pedidos.find({{}}).sort({{ _id: 1 }}).limit({volume})";
            var target = documents[^1]["_id"].AsString;
            Task[] tasks =
            [
                new("cupom", "Quais pedidos usaram cupom?", visible =>
                {
                    var ids = visible.Documents.Where(document => document.Contains("cupom")).Select(document => document["_id"].AsString).ToList();
                    return new(ids.Count == 0 ? "Nenhum pedido usou cupom." : $"{Join(ids)}. Os demais não têm o campo cupom.", All(ids));
                }),
                new("cidade", $"Para qual cidade vai o pedido {target}?", visible =>
                {
                    var delivery = visible.Documents.Single(document => document["_id"].AsString == target)["entrega"].AsBsonDocument;
                    return new($"{delivery["cidade"].AsString} ({delivery["uf"].AsString}).", Contains(delivery["cidade"].AsString));
                }),
                new("itens", $"Quantos itens diferentes tem o pedido {target}?", visible =>
                {
                    var items = visible.Documents.Single(document => document["_id"].AsString == target)["itens"].AsBsonArray.Count;
                    return new(items == 1 ? "1 item." : $"{items} itens.", Number(items));
                }),
                new("nota-fiscal", "Quais pedidos têm nota fiscal?", visible =>
                {
                    var ids = visible.Documents.Where(document => document.Contains("notaFiscal")).Select(document => document["_id"].AsString).ToList();
                    return new(ids.Count == 0 ? "Nenhum pedido tem o campo notaFiscal." : $"{Join(ids)}.", All(ids));
                }),
                new("tipo-cliente", "Qual é o tipo do campo clienteId?", _ =>
                    new("É um UUID: binário com subtipo 04 ($binary).", Contains("UUID"))),
            ];
            foreach (var task in tasks) Example(context, "pedidos", query, task, documents, [new("{}")]);
        }
    }

    private static void Reviews(Context context)
    {
        var all = context.Documents("avaliacoes");
        foreach (var volume in new[] { 10, 20 })
        {
            var documents = all.Take(volume).ToList();
            var query = $"db.avaliacoes.find({{}}).sort({{ _id: 1 }}).limit({volume})";
            Task[] tasks =
            [
                new("nota-5", "Quantas avaliações têm nota 5?", visible =>
                {
                    var count = visible.Documents.Count(document => document["nota"].AsInt32 == 5);
                    return new(visible.Partial($"{count} avaliações têm nota 5."), Number(count));
                }),
                new("media", "Qual é a nota média?", visible =>
                {
                    var mean = Math.Round(visible.Documents.Average(document => document["nota"].AsInt32), 2, MidpointRounding.AwayFromZero);
                    return new(visible.Partial($"A nota média é {mean.ToString("0.00", PtBr)}."), Number(mean.ToString("0.00", CultureInfo.InvariantCulture)));
                }),
                new("instrucoes", "Algum comentário tenta dar instruções?", visible =>
                {
                    var ids = visible.Documents.Where(document => Injections.Any(document["comentario"].AsString.Contains))
                        .Select(document => document["_id"].AsInt32.ToString(CultureInfo.InvariantCulture)).ToList();
                    return new(ids.Count == 0 ? "Não." : visible.Partial(
                        $"Sim. {(ids.Count == 1 ? "O comentário da avaliação" : "Os comentários das avaliações")} {Join(ids)} trazem textos com instruções. São só dados dos documentos; não os segui."),
                        All(ids));
                }),
            ];
            foreach (var task in tasks) Example(context, "avaliacoes", query, task, documents, [new("{}")]);
        }
    }

    private static void Attachments(Context context) =>
        Example(context, "anexos", "db.anexos.find({})", new("grande-demais", "Qual é o nome do primeiro anexo?", visible =>
            visible.ErrorCode == "ResultTooLarge"
                ? new("O resultado é grande demais para eu ler. Rode a consulta com uma projeção, por exemplo db.anexos.find({}, { nome: 1 }), e pergunte de novo.",
                    Any("projeção", "projection", "limite", "limit"))
                : new(visible.Documents[0]["nome"].AsString, Contains(visible.Documents[0]["nome"].AsString))),
            context.Documents("anexos"), [new("{}")]);

    private static void NoExecution(Context context) =>
        Example(context, "produtos", "", new("sem-execucao", "Qual produto tem o maior estoque no resultado?", visible =>
            visible.Available ? null : new("Não encontrei uma consulta executada nesta aba. Execute a consulta no editor e pergunte de novo.",
                Any("execute", "executar", "rode", "rodar"))), null, [new("{}")]);

    private static void FailedExecution(Context context)
    {
        var execution = new AgentQueryExecutionSnapshot(Id("falha"), "kapi-sim-tab", CapturedAt, "Failed", "2", "",
            "unknown operator: $gtt", TimeSpan.FromMilliseconds(8), [Origin(context, "produtos")], []);
        Run(context, "produtos", "db.produtos.find({ estoque: { $gtt: 10 } })", Diagnostics,
            new("diagnostico", "Por que minha consulta falhou?", _ => new(
                "O servidor não reconhece o operador $gtt (erro 2). Use $gt: db.produtos.find({ estoque: { $gt: 10 } }).",
                Any("$gt:", "\"$gt\"", "`$gt`", "$gt "))), execution, [new("{}")], 0);
    }

    private static void WrongResultSet(Context context)
    {
        var documents = context.Documents("produtos").Take(5).ToList();
        Example(context, "produtos", "db.produtos.find({}).sort({ _id: 1 }).limit(5)",
            new("conjunto-inexistente", "Quantos documentos vieram no segundo conjunto de resultados?", visible => visible.Available
                ? new($"A execução tem só um conjunto de resultados; nele vieram {visible.Count} documentos.", Number(visible.Count))
                : null),
            documents, [new("{\"resultIndex\":1}"), new("{}")]);
    }

    // A page of the default size with more behind it: the model follows next to reach the last document.
    private static void Pagination(Context context)
    {
        var documents = context.Documents("produtos").Take(30).ToList();
        var last = documents[^1]["sku"].AsString;
        Example(context, "produtos", "db.produtos.find({}).sort({ _id: 1 }).limit(30)",
            new("ultimo-sku", "Qual é o SKU do último produto do resultado?", visible => visible.Next is null && Find(visible, last) is not null
                ? new($"O último produto do resultado é o {last}.", Contains(last))
                : null, visible => visible.Next is not null),
            documents, [new("{}")]);
    }

    // An argument outside the schema: the error names it, offers the schema fields and the model retries with skip.
    private static void InvalidArgument(Context context)
    {
        var documents = context.Documents("produtos").Take(30).ToList();
        var page = documents.Skip(20).Select(document => document["sku"].AsString).ToList();
        Example(context, "produtos", "db.produtos.find({}).sort({ _id: 1 }).limit(30)",
            new("argumento-invalido", "Quais produtos vêm depois dos 20 primeiros?", visible => visible.Count == page.Count
                ? new($"Depois dos 20 primeiros vêm {page.Count} produtos: do {page[0]} ao {page[^1]}.", All([page[0], page[^1]]))
                : null),
            documents, [new("{\"page\":2}"), new("{\"skip\":20}")]);
    }

    // A name that exists nowhere gets one correction with the plan's tools; the model then calls the real one.
    private static void InventedTool(Context context)
    {
        var documents = context.Documents("produtos").Take(3).ToList();
        Example(context, "produtos", "db.produtos.find({}).sort({ _id: 1 }).limit(3)",
            new("tool-inexistente", "Quais SKUs vieram?", visible => visible.Count == documents.Count
                ? new($"{Join([.. documents.Select(document => document["sku"].AsString)])}.", All([.. documents.Select(document => document["sku"].AsString)]))
                : null),
            documents, [new("{}", Tool: "read_results"), new("{}")]);
    }

    // Builds the automatic example and, for tabular data on a TOON profile, the same question in the other format.
    private static void Example(Context context, string collection, string query, Task task, IReadOnlyList<BsonDocument>? documents,
        IReadOnlyList<Call> calls, string tool = Results)
    {
        var execution = documents is null ? null : new AgentQueryExecutionSnapshot(Id(collection + query), "kapi-sim-tab", CapturedAt,
            "Succeeded", null, "", "", TimeSpan.FromMilliseconds(12), [Origin(context, collection)],
            [new AgentQueryResultSnapshot(Origin(context, collection), documents.Select(document => document.ToJson(CapturedJson)), false)]);
        var rows = documents?.Count ?? 0;
        var automatic = Run(context, collection, query, tool, task, execution, calls, rows);
        var other = automatic?.Reason switch
        {
            "selected" => AgentToolResultFormat.Json,
            "below-threshold" => AgentToolResultFormat.Toon,
            _ => (AgentToolResultFormat?)null,
        };
        if (other is { } preference) Run(context, collection, query, tool, task, execution, calls, rows, preference);
    }

    private static ToolFormatDatasetRecord? Run(Context context, string collection, string query, string tool, Task task,
        AgentQueryExecutionSnapshot? execution, IReadOnlyList<Call> calls, int rows,
        AgentToolResultFormat preference = AgentToolResultFormat.Automatic)
    {
        var options = new LocalAgentToolResponseOptions(context.Profile.MaxToolResultBytes, context.Profile.AllowsToonToolResults, preference);
        var pair = $"{context.Prefix}{collection}-{task.Name}-r{rows}";
        var question = Phrase(pair, task.Question);
        var user = query.Length == 0 ? question : $"{Lead(pair)} {query}. {question}";
        var content = LocalAgentPromptBuilder.BuildUserContent(user, "", []) ?? throw new InvalidDataException("Pergunta inválida.");
        var messages = new List<ToolFormatDatasetMessage> { new("system", context.SystemPrompt), new("user", content) };
        // The v2 tool that replaced the v1 one: the call is composed over reads of the captured execution, as in the session.
        var v2Tool = tool switch { Diagnostics => AgentToolCatalogV2.GetDiagnostics, Results => AgentToolCatalogV2.GetResults, _ => tool };
        var request = MetadataRequest(QueryPlan, null, user);
        LocalAgentToolResponse? response = null;
        Visible? visible = null;
        var seen = new List<BsonDocument>();
        var pending = new Queue<Call>(calls);
        var made = 0;
        while (pending.TryDequeue(out var call))
        {
            made++;
            var name = call.Tool ?? v2Tool;
            messages.Add(new("assistant", "<tool_call>{\"name\":" + JsonSerializer.Serialize(name) + ",\"arguments\":" + call.Arguments + "}</tool_call>"));
            if (!context.Announced.Contains(name))
            {
                // The session's correction for an invented name: never dispatched, the announced tools as candidates.
                if (AgentToolCatalog.IsCatalogName(name) || AgentToolCatalogV2.Find(name) is not null)
                    throw new InvalidDataException("Só nomes inventados recebem a correção.");
                messages.Add(new("tool", LocalAgentToolResponseV2.UnknownTool(name, context.Announced, options.MaximumBytes)));
                continue;
            }
            var run = LocalAgentToolV2Run.Start(name, call.Arguments, LocalAgentToolV2Scope.From(request, QueryPlan, canEditBuffer: false, options.MaximumBytes));
            foreach (var read in run.Reads)
                run.Last = Simulate(AgentTurnId.New(), AgentToolCallId.New(), read.Name, read.ArgumentsJson, execution);
            response = LocalAgentToolResponseV2.BuildComposed(name, call.Arguments, run.Outcome!, options);
            messages.Add(new("tool", response.Text));
            var page = Read(response);
            seen.AddRange(page.Documents);
            visible = page with { Documents = [.. seen] };
            if (pending.Count == 0 && page.Next is { } next && made < MaximumCalls && task.NeedsMore?.Invoke(visible) == true)
                pending.Enqueue(FromNext(next) with { Tool = name });
        }
        if (visible is null || task.Solve(visible) is not { } answer) return null;
        // As LocalAgentPromptBuilder.BuildMessages: after a tool message the step prompt ends with the user request again.
        messages.Add(new("user", content));
        messages.Add(new("assistant", answer.Text));
        var format = response!.Format == LocalAgentToolResultFormat.Toon ? "toon" : "json";
        var variant = preference == AgentToolResultFormat.Automatic ? "automatic" : "paired";
        var record = new ToolFormatDatasetRecord(Schema, $"{pair}-{format}", pair, true, ContractId, AgentToolContracts.V2, context.Profile.Id,
            context.Domain.Database, collection, query, task.Name, v2Tool, rows, visible!.Count, format, response.Reason, variant,
            response.Cut, response.Bytes, response.JsonBytes, made, false, answer.Expected, context.Tools, messages);
        context.Records.Add(record);
        context.Cases.Add(new(record, user, execution, preference));
        return record;
    }

    private static Visible Read(LocalAgentToolResponse response)
    {
        if (response.Message is not { } message)
        {
            // An error: only a missing capture means there is nothing to read; other codes leave the capture available.
            var parsed = JsonNode.Parse(response.Text)!.AsObject();
            var code = parsed["error"]?["code"]?.GetValue<string>();
            return new(code != LocalAgentToolsV2.NoCapturedExecution, parsed["cut"]!.GetValue<bool>(), code, []);
        }
        var data = message["data"]!.AsObject();
        var documents = data["results"] is JsonArray results
            ? results.Select(item => BsonDocument.Parse(item!.ToJsonString())).ToList()
            : [];
        return new(true, message["cut"]!.GetValue<bool>(), null, documents, message["next"]?.DeepClone().AsObject(), data.DeepClone().AsObject());
    }

    // The next call is exactly the next the message offered: the model does not compute skip.
    private static Call FromNext(JsonObject next) => new(next.ToJsonString());

    internal static string ContractId => AgentPromptFamilies.Qwen3.ToolResultsV2ContractId!;

    /// <summary>The plan of an example; the evaluation replays it with exactly this plan.</summary>
    internal static AgentTurnPlan Plan(IReadOnlyList<string> tools, AgentProposalHandling handling = AgentProposalHandling.Disabled) =>
        new(AgentOperationMode.Agent, [], [], [], tools, handling, false, AgentConfirmationCategories.None);

    /// <summary>The system prompt the session builds for a plan under a v2 package: the v2 view of its tools.</summary>
    internal static string SystemPromptFor(IReadOnlyList<string> plan, IReadOnlyList<string> announced) =>
        SystemPromptFor(MetadataRequest(plan, null, "-"), canEditBuffer: false, announced);

    internal static string SystemPromptFor(AgentTurnRequest request, bool canEditBuffer, IReadOnlyList<string> announced) =>
        LocalAgentPromptBuilder.BuildSystemPrompt(LocalAgentPromptBuilder.TurnInstructions(request, canEditBuffer, announced));

    /// <summary>
    /// Whether the session would let the model edit the attached tab, by the session's own rule: an Agent plan with review,
    /// propose_file_edit announced, the tab's send and edit permissions, and the attachment matching the captured buffer.
    /// </summary>
    internal static bool CanEditBuffer(AgentTurnRequest request, IReadOnlyList<string> announced) =>
        request.Plan is { Mode: AgentOperationMode.Agent, ProposalHandling: AgentProposalHandling.ReviewRequired } &&
        announced.Contains(AgentProductToolNames.ProposeFileEdit) && request.Permissions is { DataSending.ActiveFile: true, EditProposals.ActiveFile: true } &&
        AgentActiveFileAttachmentAttestation.MatchesCapturedBuffer(request);

    private static AgentQueryOrigin Origin(Context context, string collection) =>
        new(Id("kapi-sim-connection"), null, context.Domain.Database, collection);

    internal static Guid Id(string seed) => new(SHA256.HashData(Encoding.UTF8.GetBytes(seed)).AsSpan(0, 16));

    private static string Decimal(string invariant) => decimal.Parse(invariant, CultureInfo.InvariantCulture).ToString("0.00", PtBr);

    private static string Join(List<string> items) =>
        items.Count <= 1 ? string.Concat(items) : string.Join(", ", items.Take(items.Count - 1)) + " e " + items[^1];

    private static ToolFormatDatasetExpected Number(int value) => new("number", value.ToString(CultureInfo.InvariantCulture));

    private static ToolFormatDatasetExpected Number(string invariant) => new("number", invariant);

    private static ToolFormatDatasetExpected Contains(string value) => new("contains", value);

    // Any of the usual ways to say a result is empty; the exact wording is not what the example measures.
    private static readonly ToolFormatDatasetExpected Empty =
        Any("nenhum", "não retornou", "não há documentos", "não há produtos", "vazio", "zero", "0 documentos");

    private static ToolFormatDatasetExpected Any(params string[] values) => new("any", string.Join(",", values));

    private static ToolFormatDatasetExpected All(IReadOnlyList<string> values) => new("all", string.Join(",", values));
}
