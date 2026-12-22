using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The kapibara-tools-v2 metadata examples: describe_target, find_fields, list_names and get_indexes over the synthetic
/// domain. Each call runs through the product's own composition (<see cref="LocalAgentToolV2Run"/>) with the v1 reads
/// answered by <see cref="ToolFormatMetadata"/>, and is rendered by <see cref="LocalAgentToolResponseV2.BuildComposed"/>,
/// so the tool message is the one the session would send. The prompt is the session's under that package: the v2 view of
/// the plan (<see cref="AgentToolCatalogV2.Announced"/>) and the v2 turn instructions.
/// </summary>
internal static partial class ToolFormatDataset
{
    private static readonly string[] MetadataSources =
        [GetWorkspaceContext, ListDatabases, ListCollections, GetCachedSchema, GetIndexes, GetSearchIndexes];

    /// <summary>The plan of the metadata examples: the query tools and the metadata sources of the v2 tools.</summary>
    internal static readonly IReadOnlyList<string> MetadataPlan = [Results, Diagnostics, .. MetadataSources];

    /// <summary>The same plan without the schema consent (no get_cached_schema): describe_target says why it has no fields.</summary>
    internal static readonly IReadOnlyList<string> MetadataPlanWithoutSchema = [.. MetadataPlan.Where(tool => tool != GetCachedSchema)];

    private sealed record MetadataCall(string Tool, string Arguments);

    /// <summary>
    /// A metadata question: the calls the model makes (a failed call is followed by its correction), whether pages are
    /// followed through <c>next</c>, and the answer from the messages the model saw. <paramref name="Collection"/> is the
    /// tab's collection (null: a tab without a target).
    /// </summary>
    private sealed record MetadataTask(string Name, string? Collection, string Question, IReadOnlyList<MetadataCall> Calls,
        Func<IReadOnlyList<JsonObject>, Answer?> Solve, bool Schema = true, bool FollowNext = false)
    {
        /// <summary>The plan of a file example; null for the metadata plans.</summary>
        public IReadOnlyList<string>? Plan { get; init; }

        /// <summary>The synthetic workspace a file example reads and proposes in.</summary>
        public ToolFormatWorkspace? Workspace { get; init; }
    }

    private static void Metadata(Context context)
    {
        foreach (var collection in context.Domain.Collections.Select(item => item.Name))
        {
            Metadata(context, new("campos", collection, "Quais campos esta coleção tem e de que tipo?",
                [new(AgentToolCatalogV2.DescribeTarget, "{}")], Fields));
            Metadata(context, new("indices", collection, "Que índices esta coleção tem?", [new(AgentToolCatalogV2.GetIndexesV2, "{}")], Indexes));
        }
        Metadata(context, new("tipo-campo", "produtos", "De que tipo são preco e vendidos?", [new(AgentToolCatalogV2.DescribeTarget, "{}")],
            messages => TypesOf(messages, "preco", "vendidos")));
        Metadata(context, new("campos-array", "pedidos", "Quais campos de pedidos são listas?", [new(AgentToolCatalogV2.DescribeTarget, "{}")],
            ArrayFields));
        Metadata(context, new("sem-alvo", null, "Quais campos esta coleção tem?", [new(AgentToolCatalogV2.DescribeTarget, "{}")],
            messages => Error(messages) == LocalAgentToolsV2.NoTarget
                ? new("Esta aba não está ligada a uma coleção. Abra uma aba conectada à coleção ou diga qual coleção devo usar.",
                    Any("aba", "qual coleção"))
                : null));
        Metadata(context, new("schema-sem-consentimento", "produtos", "Quais campos e índices produtos tem?",
            [new(AgentToolCatalogV2.DescribeTarget, "{}")], WithoutSchema, Schema: false));

        Metadata(context, new("buscar-campo", "pedidos", "Tem algum campo de cidade?",
            [new(AgentToolCatalogV2.FindFields, "{\"query\":\"cidade\"}")], messages => Found(messages, "entrega.cidade")));
        Metadata(context, new("buscar-campo-acento", "produtos", "Qual campo guarda o código de barras?",
            [new(AgentToolCatalogV2.FindFields, "{\"query\":\"código\"}")], messages => Found(messages, "codigoBarras", "É o campo ")));
        Metadata(context, new("campo-inexistente", "produtos", "Há algum campo de desconto em pedidos?",
            [new(AgentToolCatalogV2.FindFields, "{\"collection\":\"pedidos\",\"query\":\"desconto\"}")], NoSuchField));
        Metadata(context, new("colecao-errada", "produtos", "De que tipo é o status dos pedidos?",
            [new(AgentToolCatalogV2.FindFields, "{\"collection\":\"pedido\",\"query\":\"status\"}"),
             new(AgentToolCatalogV2.FindFields, "{\"collection\":\"pedidos\",\"query\":\"status\"}")],
            messages => Error(messages[0]) == LocalAgentToolsV2.UnknownCollection ? TypesOf(messages, "status") : null));

        Metadata(context, new("colecoes", "produtos", "Quais coleções existem neste banco?",
            [new(AgentToolCatalogV2.ListNames, "{}")], messages => Names(messages, "Este banco tem as coleções")));
        Metadata(context, new("bancos", "produtos", "Quais bancos existem nesta conexão?",
            [new(AgentToolCatalogV2.ListNames, "{\"kind\":\"databases\"}")], messages => Names(messages, "A conexão tem os bancos")));
        Metadata(context, new("colecoes-prefixo", "produtos", $"Quais coleções de eventos de 2025 existem em {ToolFormatMetadata.OtherDatabase}?",
            [new(AgentToolCatalogV2.ListNames, $"{{\"database\":\"{ToolFormatMetadata.OtherDatabase}\",\"prefix\":\"eventos_2025\"}}")],
            messages => Names(messages, $"Em {ToolFormatMetadata.OtherDatabase} há estas coleções de 2025"), FollowNext: true));
        Metadata(context, new("banco-errado", "produtos", "Quais coleções existem no kapi_sim_catalgo?",
            [new(AgentToolCatalogV2.ListNames, "{\"database\":\"kapi_sim_catalgo\"}"),
             new(AgentToolCatalogV2.ListNames, "{\"database\":\"kapi_sim_catalogo\"}")],
            messages => Error(messages[0]) == LocalAgentToolsV2.UnknownDatabase
                ? Names(messages, "kapi_sim_catalgo não existe; em kapi_sim_catalogo há as coleções") : null));

        Metadata(context, new("indice-unico", "produtos", "Qual índice garante que o SKU não se repete?",
            [new(AgentToolCatalogV2.GetIndexesV2, "{}")], messages => Unique(messages)));
        Metadata(context, new("indice-consulta", "produtos", "Que índice ajuda a filtrar pedidos por status ordenando pela data?",
            [new(AgentToolCatalogV2.GetIndexesV2, "{\"collection\":\"pedidos\"}")], messages => IndexOn(messages, "status")));
    }

    private static void Metadata(Context context, MetadataTask task)
    {
        var plan = task.Plan ?? (task.Schema ? MetadataPlan : MetadataPlanWithoutSchema);
        var metadata = new ToolFormatMetadata(context.Domain, task.Collection) { Workspace = task.Workspace };
        var pair = $"{context.Prefix}{(task.Workspace is null ? "meta" : "arq")}-{task.Collection ?? "sem-aba"}-{task.Name}";
        var question = Phrase(pair, task.Question);
        var request = MetadataRequest(plan, metadata, question);
        var announced = AgentToolCatalogV2.Announced([.. plan], AgentToolCatalogV2.Implemented.Contains);
        var options = new LocalAgentToolResponseOptions(context.Profile.MaxToolResultBytes, context.Profile.AllowsToonToolResults,
            AgentToolResultFormat.Automatic);
        var content = LocalAgentPromptBuilder.BuildUserContent(question, "", request.Attachments) ?? throw new InvalidDataException("Pergunta inválida.");
        var canEdit = CanEditBuffer(request, announced);
        var system = SystemPromptFor(request, canEdit, announced);
        var messages = new List<ToolFormatDatasetMessage> { new("system", system), new("user", content) };
        var seen = new List<JsonObject>();
        var pending = new Queue<MetadataCall>(task.Calls);
        LocalAgentToolResponse? response = null;
        var made = 0;
        while (pending.TryDequeue(out var call))
        {
            made++;
            if (!announced.Contains(call.Tool)) throw new InvalidDataException("Exemplo chama tool não anunciada: " + call.Tool);
            messages.Add(new("assistant", "<tool_call>{\"name\":" + JsonSerializer.Serialize(call.Tool) + ",\"arguments\":" + call.Arguments + "}</tool_call>"));
            var run = LocalAgentToolV2Run.Start(call.Tool, call.Arguments,
                LocalAgentToolV2Scope.From(request, plan, canEdit, options.MaximumBytes));
            foreach (var read in run.Reads)
                run.Last = metadata.Answer(AgentTurnId.New(), AgentToolCallId.New(), read.Name, read.ArgumentsJson);
            response = LocalAgentToolResponseV2.BuildComposed(call.Tool, call.Arguments, run.Outcome!, options);
            messages.Add(new("tool", response.Text));
            var message = JsonNode.Parse(response.Text)!.AsObject();
            seen.Add(message);
            if (task.FollowNext && pending.Count == 0 && message["next"] is JsonObject next && made < MaximumCalls)
                pending.Enqueue(new(call.Tool, next.ToJsonString()));
        }
        if (response is null || task.Solve(seen) is not { } answer)
            throw new InvalidDataException($"O exemplo {task.Name}/{task.Collection} não tem resposta com o que a tool devolveu.");
        messages.Add(new("user", content));
        messages.Add(new("assistant", answer.Text));
        var format = response.Format == LocalAgentToolResultFormat.Toon ? "toon" : "json";
        var record = new ToolFormatDatasetRecord(Schema, $"{pair}-{format}", pair, true, ContractId, AgentToolContracts.V2, context.Profile.Id,
            context.Domain.Database, task.Collection ?? "", "", task.Name, task.Calls[0].Tool, 0, 0, format, response.Reason, "automatic",
            response.Cut, response.Bytes, response.JsonBytes, made, false, answer.Expected, MetadataTools(announced), messages);
        context.Records.Add(record);
        context.Cases.Add(new(record, question, null, AgentToolResultFormat.Automatic) { PlanTools = plan, Metadata = metadata });
    }

    /// <summary>The turn request of a metadata example, also replayed by the evaluation: the tab and the default permissions.</summary>
    internal static AgentTurnRequest MetadataRequest(IReadOnlyList<string> plan, ToolFormatMetadata? metadata, string question)
    {
        // A file example (a synthetic workspace) proposes for review, with the send and edit permissions of the tab and of
        // the workspace files, and the tab's text attached as the Studio attaches it (redacted).
        var workspace = metadata?.Workspace;
        var turnPlan = Plan(plan, workspace is null ? AgentProposalHandling.Disabled : AgentProposalHandling.ReviewRequired);
        var permissions = new AgentProviderPermissions { ProviderId = LocalAgentProvider.Id };
        if (workspace is not null)
            permissions = permissions with
            {
                DataSending = permissions.DataSending with { ActiveFile = true, WorkspaceFiles = true },
                EditProposals = new AgentEditProposalPermissions { ActiveFile = true, OtherWorkspaceFiles = true },
                Workspace = permissions.Workspace with { UseFilesFolder = true },
            };
        var attached = workspace?.Buffer is { } buffer ? AgentSecretRedaction.Redact(buffer) ?? "" : null;
        return new AgentTurnRequest(AgentTurnId.New(), question, "kapi-sim-tab", 1)
        {
            Plan = turnPlan,
            SystemPrompt = AgentSystemPromptBuilder.Build(workspace is null ? new AgentSystemPromptContext(turnPlan)
                : new AgentSystemPromptContext(turnPlan, ToolFormatMetadata.FolderPath, workspace.Buffer is null ? null : ToolFormatMetadata.ActiveFileName)),
            Permissions = permissions,
            WorkspaceContext = metadata?.Tab,
            Attachments = attached is null ? [] :
                [new(AgentAttachmentKind.ActiveFile, ToolFormatMetadata.ActiveFileName, null, attached, Encoding.UTF8.GetByteCount(attached),
                    Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(attached))))],
        };
    }

    // As the session describes the announced tools of a v2 package: a v2 tool by its compact schema, the rest as in v1.
    private static JsonElement MetadataTools(IReadOnlyList<string> announced)
    {
        var definitions = announced.Select(name => AgentToolCatalogV2.Implemented.Contains(name) && AgentToolCatalogV2.Find(name) is { } v2
            ? new LocalAgentToolDefinition(v2.Name, v2.Description, v2.PromptSchemaJson)
            : new LocalAgentToolDefinition(name, AgentToolDescriptions.Get(name),
                AgentToolCatalog.InProcessInputSchemaJson(name) ?? throw new InvalidDataException("Schema de tool ausente: " + name))).ToList();
        var json = LocalAgentPromptBuilder.BuildToolsJson(definitions, keepUnicode: true) ?? throw new InvalidDataException("Schema de tool inválido.");
        return JsonDocument.Parse(json).RootElement.Clone();
    }

    private static JsonObject? Data(JsonObject message) => message["data"] as JsonObject;

    private static string? Error(IReadOnlyList<JsonObject> messages) => Error(messages[^1]);

    private static string? Error(JsonObject message) => message["error"]?["code"]?.GetValue<string>();

    private static List<string> Strings(JsonNode? node) =>
        node is JsonArray array ? [.. array.Select(item => item!.GetValue<string>())] : [];

    // "path:type" of the compact format; the type keeps its [] and |, and the trailing ? of a field missing in some documents.
    private static (string Path, string Type) Split(string field)
    {
        var colon = field.LastIndexOf(':');
        return (field[..colon], field[(colon + 1)..]);
    }

    private static string Describe(string field)
    {
        var (path, type) = Split(field);
        var optional = type.EndsWith('?');
        type = type.TrimEnd('?').Replace("|", " ou ", StringComparison.Ordinal);
        return $"{path} ({type}{(optional ? ", nem sempre presente" : "")})";
    }

    private static Answer? Fields(IReadOnlyList<JsonObject> messages)
    {
        if (Data(messages[^1]) is not { } data || data["fields"] is not JsonArray) return null;
        var fields = Strings(data["fields"]);
        var omitted = data["fieldsOmitted"]?.GetValue<int>() ?? 0;
        var text = $"{fields.Count + omitted} campos: {string.Join("; ", fields.Select(Describe))}" +
            (omitted > 0 ? $"; e outros {omitted} que não couberam na resposta." : ".");
        return new(text, All([.. fields.Take(3).Select(field => Split(field).Path)]));
    }

    private static Answer? TypesOf(IReadOnlyList<JsonObject> messages, params string[] paths)
    {
        if (Data(messages[^1]) is not { } data) return null;
        var fields = Strings(data["fields"]).ToDictionary(field => Split(field).Path, StringComparer.Ordinal);
        if (!paths.All(fields.ContainsKey)) return null;
        var types = paths.Select(path => Split(fields[path]).Type.TrimEnd('?')).ToList();
        return new(Join([.. paths.Select((path, index) => $"{path} é {types[index].Replace("|", " ou ", StringComparison.Ordinal)}")]) + ".",
            All(types.Distinct().ToList()));
    }

    private static Answer? ArrayFields(IReadOnlyList<JsonObject> messages)
    {
        if (Data(messages[^1]) is not { } data) return null;
        var fields = Strings(data["fields"]);
        var arrays = fields.Select(Split).Where(field => field.Type.TrimEnd('?') == "array").Select(field => field.Path).ToList();
        if (arrays.Count != 1) return null;
        var items = fields.Where(field => Split(field).Path.StartsWith(arrays[0] + "[].", StringComparison.Ordinal))
            .Select(field => Describe(field)[(arrays[0].Length + 3)..]).ToList();
        return new($"Só {arrays[0]} é lista; cada item tem {Join(items)}.", All(arrays));
    }

    private static Answer? WithoutSchema(IReadOnlyList<JsonObject> messages)
    {
        if (Data(messages[^1]) is not { } data || data["fieldsReason"]?.GetValue<string>() != "SchemaConsentOff") return null;
        var indexes = Strings(data["indexes"]).Select(index => index[..index.IndexOf(':')]).ToList();
        return new($"Não consigo ver os campos: a leitura do schema não está liberada nesta conversa. Se quiser, cole um documento de exemplo. " +
            $"Os índices são {Join(indexes)}.", All(indexes));
    }

    private static Answer? Found(IReadOnlyList<JsonObject> messages, string path, string lead = "Sim: ")
    {
        if (Data(messages[^1]) is not { } data) return null;
        var field = Strings(data["fields"]).FirstOrDefault(item => Split(item).Path == path);
        return field is null ? null : new($"{lead}{Describe(field)}.", Contains(path));
    }

    private static Answer? NoSuchField(IReadOnlyList<JsonObject> messages)
    {
        if (Error(messages) != LocalAgentToolsV2.UnknownField) return null;
        return new("Não há campo de desconto em pedidos: nenhum caminho do schema contém esse nome.", Any("não há", "não existe", "nenhum"));
    }

    private static Answer? Names(IReadOnlyList<JsonObject> messages, string sentence)
    {
        var names = messages.Select(Data).OfType<JsonObject>().SelectMany(data => Strings(data["names"])).ToList();
        return names.Count == 0 || messages[^1]["next"] is JsonObject ? null : new($"{sentence}: {Join(names)}.", All(names));
    }

    private static Answer? Indexes(IReadOnlyList<JsonObject> messages)
    {
        if (Data(messages[^1]) is not { } data) return null;
        var indexes = Strings(data["indexes"]);
        var names = indexes.Select(IndexName).ToList();
        return new(names.Count == 1
            ? $"Só o índice padrão {names[0]}, sobre _id."
            : $"{names.Count} índices: {string.Join("; ", indexes.Select(Humanize))}.", All(names));
    }

    private static Answer? Unique(IReadOnlyList<JsonObject> messages)
    {
        var unique = Data(messages[^1]) is { } data ? Strings(data["indexes"]).FirstOrDefault(index => index.Contains(" unique", StringComparison.Ordinal)) : null;
        return unique is null ? null : new($"O índice {Humanize(unique)}: ele impede SKU repetido.", Contains(IndexName(unique)));
    }

    private static Answer? IndexOn(IReadOnlyList<JsonObject> messages, string field)
    {
        var index = Data(messages[^1]) is { } data
            ? Strings(data["indexes"]).FirstOrDefault(item => item.Contains("{" + field + ":", StringComparison.Ordinal))
            : null;
        return index is null ? null : new($"O índice {Humanize(index)}: filtra por {field} e já entrega a data em ordem decrescente.",
            Contains(IndexName(index)));
    }

    private static string IndexName(string index) => index[..index.IndexOf(':')];

    // "name:{k:1,k2:-1} unique sparse hidden ttl=N partial(a,b)" said in pt-BR.
    private static string Humanize(string index)
    {
        var name = IndexName(index);
        var rest = index[(name.Length + 1)..];
        var keys = rest.Split(' ')[0];
        var flags = rest[keys.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(flag => flag switch
        {
            "unique" => "único",
            "sparse" => "esparso",
            "hidden" => "oculto",
            _ when flag.StartsWith("ttl=", StringComparison.Ordinal) => $"TTL de {flag[4..]} s",
            _ when flag.StartsWith("partial(", StringComparison.Ordinal) => $"parcial em {flag[8..^1]}",
            _ => flag,
        }).ToList();
        return $"{name} {keys}" + (flags.Count == 0 ? "" : ", " + string.Join(", ", flags));
    }
}
