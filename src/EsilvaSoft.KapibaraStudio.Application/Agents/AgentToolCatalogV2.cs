using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// One tool of the <c>kapibara-tools-v2</c> catalog (docs/MVP/contratos/tools-agentes-v2.md). <paramref name="Sources"/>
/// are the v1 tools whose permissions it reuses: it is offered only when the turn plan already contains at least one of
/// them, so the v2 view never reaches anything the v1 plan does not. <paramref name="Replaces"/> are the v1 tools it
/// takes the place of in the catalog announced to the model.
/// </summary>
internal sealed record AgentToolV2(string Name, string Description, string InputSchemaJson, IReadOnlyList<string> Sources,
    IReadOnlyList<string> Replaces, IReadOnlyList<AgentPermission> Permissions)
{
    /// <summary>
    /// The schema announced to the model: <see cref="InputSchemaJson"/> without the limits that only validation needs
    /// (string and array lengths, closed objects, a zero minimum and maxima of 1,000 or more). Arguments are still
    /// validated against the full schema. It keeps the whole catalog near the 1,200 tokens of the spec.
    /// </summary>
    public string PromptSchemaJson { get; } = Compact(InputSchemaJson);

    private static string Compact(string schemaJson)
    {
        var node = JsonNode.Parse(schemaJson)!;
        Strip(node);
        return node.ToJsonString();

        static void Strip(JsonNode? current)
        {
            switch (current)
            {
                case JsonObject obj:
                    foreach (var key in obj.Select(static pair => pair.Key).ToList())
                    {
                        var value = obj[key];
                        if (key is "minLength" or "maxLength" or "minItems" or "maxItems" or "additionalProperties" ||
                            key == "minimum" && value is JsonValue minimum && minimum.TryGetValue<int>(out var low) && low == 0 ||
                            key == "maximum" && value is JsonValue maximum && maximum.TryGetValue<int>(out var high) && high >= 1000)
                            obj.Remove(key);
                        else Strip(value);
                    }
                    break;
                case JsonArray array:
                    foreach (var item in array) Strip(item);
                    break;
            }
        }
    }
}

/// <summary>
/// The <c>kapibara-tools-v2</c> catalog closed for 0.16.0: names, v3 descriptions (pt-BR, version
/// <see cref="DescriptionsVersion"/>), input schemas and how each tool maps onto the v1 permissions. The catalog is a view
/// over the same handlers and ports: a v2 tool reaches the model only once its handler is registered and the turn plan
/// holds one of its v1 sources. Until then the model keeps the v1 tool it would replace.
/// </summary>
internal static class AgentToolCatalogV2
{
    public const string DescriptionsVersion = "kapibara-tool-descriptions-v3";

    public const string DescribeTarget = "describe_target";
    public const string FindFields = "find_fields";
    public const string ListNames = "list_names";
    public const string GetIndexesV2 = "get_indexes";
    public const string SummarizeResults = "summarize_results";
    public const string GetResults = "get_results";
    public const string GetDiagnostics = "get_diagnostics";
    public const string ValidateQuery = "validate_query";
    public const string MongoReference = "mongo_reference";
    public const string ReadFile = "read_file";

    private static readonly ReadOnlyCollection<AgentToolV2> All = Array.AsReadOnly<AgentToolV2>(
    [
        new(DescribeTarget,
            "Descreve o alvo da aba (ou a coleção indicada): campos em caminho:tipo, índices e o arquivo ativo. Não lê documentos.",
            """{"type":"object","additionalProperties":false,"properties":{"collection":{"type":"string","minLength":1,"maxLength":255},"database":{"type":"string","minLength":1,"maxLength":255}}}""",
            [GetWorkspaceContext], [GetWorkspaceContext, GetCachedSchema, GetIndexes, GetSearchIndexes],
            [AgentPermission.ReadMetadata, AgentPermission.ReadSchema]),
        new(FindFields,
            "Busca campos do schema em cache por parte do caminho, sem acento e sem diferenciar maiúsculas.",
            """{"type":"object","additionalProperties":false,"required":["query"],"properties":{"query":{"type":"string","minLength":1,"maxLength":128},"collection":{"type":"string","minLength":1,"maxLength":255},"limit":{"type":"integer","minimum":1,"maximum":50,"default":10}}}""",
            [GetCachedSchema], [], [AgentPermission.ReadSchema]),
        new(ListNames,
            "Lista as coleções (padrão) ou os bancos da conexão da aba, com filtro opcional por prefixo.",
            """{"type":"object","additionalProperties":false,"properties":{"kind":{"type":"string","enum":["collections","databases"],"default":"collections"},"database":{"type":"string","minLength":1,"maxLength":255},"prefix":{"type":"string","minLength":1,"maxLength":128},"skip":{"type":"integer","minimum":0,"maximum":10000}}}""",
            [ListDatabases, ListCollections], [ListConnections, ListDatabases, ListCollections], [AgentPermission.ReadMetadata]),
        new(GetIndexesV2,
            "Lê os índices comuns e de Atlas Search de uma coleção; o padrão é a coleção da aba.",
            """{"type":"object","additionalProperties":false,"properties":{"collection":{"type":"string","minLength":1,"maxLength":255},"kind":{"type":"string","enum":["regular","search","all"],"default":"all"}}}""",
            [GetIndexes, GetSearchIndexes], [GetIndexes, GetSearchIndexes], [AgentPermission.ReadMetadata]),
        new(SummarizeResults,
            "Resume a última execução humana da aba: total de documentos e campos com tipo e frequência, sem valores.",
            """{"type":"object","additionalProperties":false,"properties":{"resultIndex":{"type":"integer","minimum":0,"maximum":9999,"default":0}}}""",
            [GetQueryResults], [], [AgentPermission.ReadDocuments]),
        new(GetResults,
            "Lê documentos da última execução humana da aba; fields traz só os caminhos pedidos. Nunca executa consulta.",
            """{"type":"object","additionalProperties":false,"properties":{"resultIndex":{"type":"integer","minimum":0,"maximum":9999,"default":0},"skip":{"type":"integer","minimum":0,"maximum":100000,"default":0},"limit":{"type":"integer","minimum":1,"maximum":100},"fields":{"type":"array","minItems":1,"maxItems":32,"items":{"type":"string","minLength":1,"maxLength":256}}}}""",
            [GetQueryResults], [GetQueryResults], [AgentPermission.ReadDocuments]),
        new(GetDiagnostics,
            "Lê o erro e as últimas mensagens da última execução humana da aba.",
            """{"type":"object","additionalProperties":false,"properties":{}}""",
            [GetQueryDiagnostics], [GetQueryDiagnostics], [AgentPermission.ReadDiagnostics, AgentPermission.ReadDocuments]),
        new(ValidateQuery,
            "Valida uma consulta sem executá-la: sintaxe, operadores e campos conhecidos, com correção sugerida.",
            """{"type":"object","additionalProperties":false,"required":["code"],"properties":{"code":{"type":"string","minLength":1,"maxLength":65536},"collection":{"type":"string","minLength":1,"maxLength":255}}}""",
            [GetWorkspaceContext, GetCachedSchema], [], [AgentPermission.ReadMetadata, AgentPermission.ReadSchema]),
        new(MongoReference,
            "Consulta a referência offline de operadores e estágios pelo nome (ex.: $lookup) ou por uma descrição curta.",
            """{"type":"object","additionalProperties":false,"properties":{"name":{"type":"string","minLength":1,"maxLength":64},"query":{"type":"string","minLength":1,"maxLength":128}}}""",
            [], [], []),
        new(ReadFile,
            "Lê um arquivo de texto do workspace com linhas numeradas, a partir de startLine.",
            """{"type":"object","additionalProperties":false,"required":["path"],"properties":{"path":{"type":"string","minLength":1,"maxLength":1024},"startLine":{"type":"integer","minimum":1,"maximum":1000000,"default":1},"lines":{"type":"integer","minimum":1,"maximum":2000}}}""",
            [AgentProductToolNames.ReadWorkspaceFile], [], [AgentPermission.ReadMetadata]),
        new(ProposeFileEdit,
            "Propõe código para revisão. Sem path, vale a aba anexada. Use new_content ou edits com old_text e new_text.",
            """{"type":"object","additionalProperties":false,"properties":{"target":{"type":"string","const":"active_buffer"},"path":{"type":"string","minLength":1,"maxLength":1024},"edits":{"type":"array","minItems":1,"maxItems":50,"items":{"type":"object","additionalProperties":false,"required":["old_text","new_text"],"properties":{"old_text":{"type":"string","minLength":1,"maxLength":65536},"new_text":{"type":"string","maxLength":65536}}}},"new_content":{"type":"string","maxLength":65536},"validate":{"type":"boolean","default":true}},"not":{"required":["target","path"]},"oneOf":[{"required":["edits"]},{"required":["new_content"]}]}""",
            [ProposeFileEdit], [ProposeFileEdit], [AgentPermission.ReadMetadata]),
        new(CreateWorkspaceFile,
            "Cria um arquivo novo no workspace com confirmação explícita; nunca sobrescreve.",
            """{"type":"object","additionalProperties":false,"required":["path","content"],"properties":{"path":{"type":"string","minLength":1,"maxLength":1024},"content":{"type":"string","maxLength":65536}}}""",
            [CreateWorkspaceFile], [CreateWorkspaceFile], [AgentPermission.CreateWorkspaceFiles]),
    ]);

    /// <summary>
    /// v2 tools whose handler exists. Explicit, not read from the registry, because three v2 tools keep their v1 name
    /// (get_indexes, propose_file_edit, create_workspace_file) with another schema: the registry knowing the name does not
    /// mean the v2 handler exists. Each implementation package adds its names here.
    /// </summary>
    public static IReadOnlySet<string> Implemented { get; } = new HashSet<string>(LocalAgentToolsV2.Composed, StringComparer.Ordinal);

    /// <summary>The twelve tools of the catalog, in the order they are announced.</summary>
    public static IReadOnlyList<AgentToolV2> Tools => All;

    public static AgentToolV2? Find(string? name) => All.FirstOrDefault(tool => string.Equals(tool.Name, name, StringComparison.Ordinal));

    /// <summary>
    /// The tool names announced to a <c>kapibara-tools-v2</c> package for a turn plan. A v2 tool is announced when its
    /// handler is registered (<paramref name="implemented"/>) and the plan holds one of its v1 sources (a tool without
    /// sources, the static reference, only alongside other product tools). A v1 tool of the plan stays announced until
    /// an implemented v2 tool replaces it, announced or not: under v2 the model never sees connection ids, so a v1 tool that
    /// needs one (get_cached_schema without describe_target, for example) could not be called anyway. Nothing outside the
    /// plan's permissions is ever added.
    /// </summary>
    public static IReadOnlyList<string> Announced(IReadOnlyCollection<string> planTools, Func<string, bool> implemented)
    {
        ArgumentNullException.ThrowIfNull(planTools);
        ArgumentNullException.ThrowIfNull(implemented);
        var plan = planTools.ToHashSet(StringComparer.Ordinal);
        var v2 = All.Where(tool => implemented(tool.Name) &&
            (tool.Sources.Count == 0 ? plan.Count > 0 : tool.Sources.Any(plan.Contains))).ToList();
        var replaced = All.Where(tool => implemented(tool.Name)).SelectMany(static tool => tool.Replaces).ToHashSet(StringComparer.Ordinal);
        var names = v2.Select(tool => tool.Name).ToList();
        foreach (var tool in planTools)
            if (!replaced.Contains(tool) && !AgentProductToolNames.IsSourceOnly(tool) && !names.Contains(tool, StringComparer.Ordinal))
                names.Add(tool);
        return names;
    }
}
