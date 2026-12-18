using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentToolRegistry;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// What a v2 tool message tells the model to do next (see <c>docs/MVP/contratos/tools-agentes-v2.md</c>): <c>next</c> with the
/// ready-made arguments of the following page, and, on failures, <c>hint</c> (pt-BR, at most <see cref="MaximumHintLength"/>
/// characters), <c>field</c>/<c>expected</c> for an argument outside the schema and <c>candidates</c> (at most
/// <see cref="MaximumCandidates"/>, most similar first). Candidates only come from the tool's own schema or from the tools of
/// the turn plan: never names the model was not already shown.
/// </summary>
internal static class LocalAgentToolGuidance
{
    internal const int MaximumHintLength = 160;
    internal const int MaximumCandidates = 5;
    internal const string UnknownToolCode = "UnknownTool";
    private const int MaximumEchoLength = 48;

    /// <summary>
    /// Arguments of the page after the items <paramref name="data"/> shows, or null when it is the last page, the tool has no
    /// pagination or the next offset would leave the schema range.
    /// </summary>
    internal static JsonObject? Next(string toolName, string? argumentsJson, JsonObject data)
    {
        var arguments = ParseObject(argumentsJson) ?? [];
        switch (toolName)
        {
            case GetQueryResultsToolName:
                if (!IsTrue(data["hasMore"]) || data["results"] is not JsonArray { Count: > 0 } results) return null;
                var skip = IntegerOf(arguments["skip"]) + results.Count;
                if (skip > 100_000) return null;
                var next = new JsonObject
                {
                    ["resultIndex"] = IntegerOf(data["resultIndex"] ?? arguments["resultIndex"]),
                    ["skip"] = skip,
                };
                if (arguments["limit"] is JsonValue limit) next["limit"] = limit.DeepClone();
                return next;
            case ListDatabasesToolName or ListCollectionsToolName:
                if (!IsTrue(data["truncated"]) || data["names"] is not JsonArray { Count: > 0 } names) return null;
                var namesSkip = IntegerOf(arguments["skip"]) + names.Count;
                if (namesSkip > 10_000 || arguments["connectionId"] is not JsonValue) return null;
                var page = new JsonObject { ["connectionId"] = arguments["connectionId"]!.DeepClone() };
                if (toolName == ListCollectionsToolName)
                {
                    if (arguments["database"] is not JsonValue database) return null;
                    page["database"] = database.DeepClone();
                }
                page["skip"] = namesSkip;
                return page;
            default:
                return null;
        }
    }

    /// <summary>
    /// The <c>error</c> object of a failed call: code, hint and, when the arguments explain it, field/expected/candidates.
    /// <paramref name="catalogV2"/> reads the tool as the <c>kapibara-tools-v2</c> tool of that name (its schema and hints);
    /// <paramref name="candidates"/> are the authorized names a composed v2 call found closest to the one it was given.
    /// </summary>
    internal static JsonObject Error(string toolName, string code, string? safeMessage, string? argumentsJson,
        bool catalogV2 = false, IReadOnlyList<string>? candidates = null)
    {
        var error = new JsonObject { ["code"] = code };
        ArgumentIssue? issue = null;
        var schemaJson = catalogV2 ? AgentToolCatalogV2.Find(toolName)?.InputSchemaJson : AgentToolCatalog.InProcessInputSchemaJson(toolName);
        try { if (code == AgentToolValidation.InvalidArguments) issue = CheckArguments(schemaJson, argumentsJson); }
        // Duplicate keys or an unexpected schema shape: the hint table still applies, only the argument details are lost.
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or FormatException) { issue = null; }
        // A message the session wrote for this very call (e.g. the propose_file_edit corrections) knows more than the table.
        var hint = !string.IsNullOrWhiteSpace(safeMessage) ? safeMessage
            : (catalogV2 ? HintV2(toolName, code, issue) : null) ?? Hint(toolName, code, issue);
        if (hint is not null) error["hint"] = hint;
        if (issue is not null)
        {
            if (issue.Field is not null) error["field"] = issue.Field;
            if (issue.Expected is not null) error["expected"] = issue.Expected;
            if (issue.Candidates is { Count: > 0 } allowed) error["candidates"] = new JsonArray([.. allowed.Select(static item => (JsonNode?)item)]);
        }
        else if (candidates is { Count: > 0 })
            error["candidates"] = new JsonArray([.. candidates.Take(MaximumCandidates).Select(static item => (JsonNode?)item)]);
        return error;
    }

    /// <summary>Error object for a tool name that exists nowhere in the catalog, with the closest tools of the turn plan.</summary>
    internal static JsonObject UnknownTool(string requestedName, IEnumerable<string> planTools)
    {
        var error = new JsonObject
        {
            ["code"] = UnknownToolCode,
            ["hint"] = "Essa tool não existe. Chame uma das tools de candidates, com os argumentos do schema dela.",
        };
        var candidates = Closest(requestedName, planTools.Distinct(StringComparer.Ordinal));
        if (candidates.Count > 0) error["candidates"] = new JsonArray([.. candidates.Select(static item => (JsonNode?)item)]);
        return error;
    }

    private static string? Hint(string toolName, string code, ArgumentIssue? issue) => code switch
    {
        AgentToolValidation.InvalidArguments => issue?.Hint ?? SemanticArgumentsHint(toolName),
        AgentToolValidation.PermissionDenied => PermissionHint(toolName),
        "Denied" => "O usuário negou esta chamada. Não repita; responda com o que já tem ou explique o que falta.",
        AgentToolValidation.ResultTooLarge => TooLargeHint(toolName),
        "DeadlineExceeded" => "A tool passou do tempo. Tente de novo uma vez; se falhar, responda sem ela.",
        "Busy" => "A tool está ocupada. Tente de novo uma vez; se falhar, responda sem ela.",
        "ToolCallLimitExceeded" => "Limite de chamadas do turno atingido. Responda com o que já tem.",
        "Cancelled" => null,
        ProposalErrors.NoWorkspace => "Não há workspace aberto. Use target=active_buffer com a aba anexada ou mostre o código na resposta.",
        ProposalErrors.InvalidPath => "path inválido. Use um caminho relativo ao workspace, com / e sem .. nem unidade.",
        ProposalErrors.OutsideWorkspace => "O path sai do workspace. Use um caminho relativo dentro da pasta do workspace.",
        ProposalErrors.Excluded => "Esse arquivo está nas exclusões do workspace. Não tente outro caminho para ele; explique ao usuário.",
        ProposalErrors.TargetNotPermitted => "Destino não permitido neste turno. Use target=active_buffer se a aba estiver anexada.",
        ProposalErrors.ActiveFileNotAttached => "A aba não está anexada. Mostre o código na resposta ou peça ao usuário para anexá-la.",
        ProposalErrors.ActiveFileSnapshotMismatch or ProposalErrors.BaseChanged =>
            "O arquivo mudou desde a captura. Responda com o código e peça ao usuário para tentar de novo.",
        ProposalErrors.NotFound => "Arquivo não encontrado. Confira o path relativo ou use target=active_buffer.",
        ProposalErrors.FileTooLarge => "Arquivo grande demais para proposta. Use edits pequenos ou mostre o trecho na resposta.",
        ProposalErrors.NotText => "O arquivo não é texto. Não proponha edição nele.",
        ProposalErrors.EditNotApplicable => "old_text não aparece no arquivo. Copie o trecho exato do arquivo, com espaços e quebras de linha.",
        ProposalErrors.RedactionMarkerIntroduced => "A proposta contém marcador de redação. Não copie trechos ocultados; reescreva sem eles.",
        ProposalErrors.TargetUnavailable => "O destino não está disponível agora. Mostre o código na resposta.",
        ProposalErrors.ProposalRejected => "A proposta foi recusada. Não repita; pergunte ao usuário o que ajustar.",
        _ => null,
    };

    // kapibara-tools-v2: the connection is the tab's and never an argument, so no hint points at list_connections or ids.
    private static string? HintV2(string toolName, string code, ArgumentIssue? issue) => code switch
    {
        AgentToolValidation.InvalidArguments => issue?.Hint ?? "Argumentos fora do que a tool aceita. Revise-os pelo schema da tool.",
        LocalAgentToolsV2.NoTarget => "Sem banco ou coleção na aba. Pergunte o alvo ao usuário ou use list_names para ver os nomes.",
        LocalAgentToolsV2.UnknownCollection => "Coleção não encontrada nesse banco. Use um nome de candidates ou veja as coleções com list_names.",
        LocalAgentToolsV2.UnknownDatabase => "Banco não encontrado na conexão da aba. Use um nome de candidates ou list_names com kind=databases.",
        LocalAgentToolsV2.UnknownField => toolName == AgentToolCatalogV2.GetResults
            ? "Um caminho de fields não aparece nos documentos. Use um caminho de candidates ou summarize_results."
            : "Nenhum campo do schema contém esse texto. Tente um caminho de candidates ou describe_target.",
        LocalAgentToolsV2.NoCapturedExecution => "Não há execução capturada na aba. Peça ao usuário que execute a consulta e tente de novo.",
        LocalAgentToolsV2.UnknownName => "Esse nome não está na referência. Use um nome de candidates ou busque com query.",
        // Package 5: the target of propose_file_edit is optional (the attached tab), and read_file reads a workspace file.
        ProposalErrors.NoWorkspace when toolName == AgentProductToolNames.ProposeFileEdit =>
            "Não há workspace aberto. Para a aba anexada, omita path; senão mostre o código na resposta.",
        ProposalErrors.NoWorkspace => "Não há workspace aberto para ler arquivos. Peça ao usuário para anexar o arquivo.",
        ProposalErrors.NotFound when toolName == AgentToolCatalogV2.ReadFile =>
            "Arquivo não encontrado. Confira o path relativo ao workspace; não invente caminhos.",
        ProposalErrors.NotFound when toolName == AgentProductToolNames.ProposeFileEdit =>
            "Arquivo não encontrado. Confira o path; para criar um arquivo novo use create_workspace_file.",
        ProposalErrors.TargetNotPermitted when toolName == AgentToolCatalogV2.ReadFile =>
            "Envio desse arquivo desligado em Permissões. Peça ao usuário para anexá-lo.",
        ProposalErrors.TargetNotPermitted => "Destino não permitido neste turno. Para a aba anexada, omita path e target.",
        ProposalErrors.FileTooLarge when toolName == AgentToolCatalogV2.ReadFile =>
            "Arquivo grande demais para ler. Peça ao usuário só o trecho necessário.",
        ProposalErrors.EditNotApplicable => "old_text não aparece exatamente uma vez. Copie o trecho exato com read_file e tente de novo.",
        "FileAlreadyExists" => "O arquivo já existe e create_workspace_file nunca sobrescreve. Para alterá-lo use propose_file_edit com path.",
        "ParentDirectoryNotFound" => "A pasta do path não existe. Use uma pasta que já exista no workspace.",
        AgentToolValidation.PermissionDenied => toolName switch
        {
            AgentToolCatalogV2.GetResults or AgentToolCatalogV2.SummarizeResults or AgentToolCatalogV2.GetDiagnostics =>
                "Envio de resultados de consultas desligado. Responda sem os dados ou peça ao usuário para habilitá-lo em Permissões.",
            AgentToolCatalogV2.DescribeTarget => "Envio de metadados da aba desligado. Pergunte o alvo ao usuário ou peça para habilitá-lo em Permissões.",
            AgentToolCatalogV2.FindFields => "Envio de schema desligado. Responda sem ele ou peça ao usuário para habilitá-lo em Permissões.",
            AgentToolCatalogV2.ValidateQuery => "Validação indisponível neste turno. Revise a consulta você mesmo e responda.",
            AgentToolCatalogV2.ReadFile => "Leitura de arquivos indisponível neste turno. Peça ao usuário para anexar o arquivo.",
            AgentProductToolNames.ProposeFileEdit or AgentProductToolNames.CreateWorkspaceFile =>
                "Propostas desligadas neste turno. Mostre o código na resposta.",
            _ => "Banco ou coleção fora do escopo do turno, ou leitura desligada em Permissões. Use list_names para ver os nomes autorizados.",
        },
        AgentToolValidation.ResultTooLarge => toolName switch
        {
            AgentToolCatalogV2.DescribeTarget or AgentToolCatalogV2.FindFields => "A resposta passa do limite. Use find_fields para buscar só os campos necessários.",
            AgentToolCatalogV2.GetResults => "Um documento sozinho passa do limite. Use fields com os caminhos necessários ou summarize_results.",
            AgentToolCatalogV2.ReadFile => "Uma linha sozinha passa do limite. Peça ao usuário o trecho necessário.",
            AgentToolCatalogV2.SummarizeResults or AgentToolCatalogV2.GetDiagnostics or AgentToolCatalogV2.MongoReference =>
                "A resposta passa do limite. Responda com o que já tem.",
            _ => "A resposta passa do limite. Use prefix em list_names ou restrinja a coleção.",
        },
        _ => null,
    };

    private static string SemanticArgumentsHint(string toolName) => toolName switch
    {
        GetQueryResultsToolName => "resultIndex não existe na execução capturada. Chame com {} para o primeiro conjunto de resultados.",
        GetQueryDiagnosticsToolName or GetWorkspaceContextToolName or ListConnectionsToolName => "Esta tool não recebe argumentos. Chame com {}.",
        _ => "Argumentos fora do que a tool aceita. Revise-os pelo schema da tool.",
    };

    private static string PermissionHint(string toolName) => toolName switch
    {
        GetQueryResultsToolName or GetQueryDiagnosticsToolName =>
            "Envio de resultados de consultas desligado. Responda sem os dados ou peça ao usuário para habilitá-lo em Permissões.",
        GetCachedSchemaToolName => "Envio de schema desligado. Responda sem ele ou peça ao usuário para habilitá-lo em Permissões.",
        GetWorkspaceContextToolName => "Envio de metadados da aba desligado. Pergunte ao usuário o alvo ou peça para habilitá-lo em Permissões.",
        ListDatabasesToolName or ListCollectionsToolName or GetIndexesToolName or GetSearchIndexesToolName =>
            "Conexão, banco ou coleção fora do escopo do turno. Use só ids e nomes devolvidos por list_connections e list_databases.",
        AgentProductToolNames.ProposeFileEdit or CreateWorkspaceFileToolName =>
            "Propostas desligadas em Permissões. Mostre o código na resposta.",
        _ => "Sem permissão para esta tool neste turno. Responda com o que já tem.",
    };

    private static string TooLargeHint(string toolName) => toolName switch
    {
        GetQueryResultsToolName => "Um documento sozinho passa do limite. Peça ao usuário uma projeção só com os campos necessários.",
        GetQueryDiagnosticsToolName => "Os logs passam do limite. Peça ao usuário o trecho do erro.",
        _ => "A resposta passa do limite do modelo. Restrinja o alvo ou peça ao usuário só o trecho necessário.",
    };

    private sealed record ArgumentIssue(string? Field, string? Expected, IReadOnlyList<string>? Candidates, string Hint);

    /// <summary>
    /// First problem of the arguments against the tool's input schema (closed object of simple properties). Null when the
    /// schema is unknown or accepts them: the handler refused a value only it can judge (e.g. a result index out of range).
    /// </summary>
    private static ArgumentIssue? CheckArguments(string? schemaJson, string? argumentsJson)
    {
        // Without the call (a caller that does not pass it) there is nothing to point at.
        if (argumentsJson is null || schemaJson is null || ParseObject(schemaJson) is not { } schema)
            return null;
        var properties = schema["properties"] as JsonObject ?? [];
        var names = properties.Select(static entry => entry.Key).ToArray();
        if (ParseObject(argumentsJson) is not { } arguments)
            return new(null, "objeto JSON", null, "Os argumentos devem ser um objeto JSON" + (names.Length == 0 ? ": chame com {}." : " com os campos do schema."));

        foreach (var (name, _) in arguments)
        {
            if (properties.ContainsKey(name)) continue;
            var field = Echo(name);
            if (names.Length == 0) return new(field, "{}", null, "Esta tool não recebe argumentos. Chame com {}.");
            return new(field, null, Closest(name, names), Bounded($"Campo {field} não existe nesta tool. Use um dos campos de candidates."));
        }
        foreach (var required in (schema["required"] as JsonArray ?? []).Select(static item => item?.GetValue<string>()))
        {
            if (required is null || arguments.ContainsKey(required)) continue;
            return new(required, "obrigatório", null, $"Informe {required}, obrigatório nesta tool.");
        }
        foreach (var (name, value) in arguments)
        {
            if (properties[name] is not JsonObject property || Violation(property, value) is not { } expected) continue;
            IReadOnlyList<string>? allowed = property["const"] is JsonValue constant ? [constant.ToJsonString().Trim('"')]
                : property["enum"] is JsonArray values ? [.. values.OfType<JsonValue>().Select(static item => item.ToJsonString().Trim('"')).Take(MaximumCandidates)]
                : null;
            return new(name, expected, allowed, Bounded($"Corrija {name}: esperado {expected}."));
        }
        return null;
    }

    /// <summary>True when the arguments are a JSON object the schema accepts (closed object of simple properties).</summary>
    internal static bool Accepts(string schemaJson, string argumentsJson)
    {
        try { return ParseObject(argumentsJson) is { } arguments && arguments.Count >= 0 && CheckArguments(schemaJson, argumentsJson) is null; }
        // Duplicate keys and other shapes the parser refuses are refused here too.
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or FormatException) { return false; }
    }

    private static string? Violation(JsonObject property, JsonNode? value)
    {
        var type = property["type"] is JsonValue typeValue && typeValue.TryGetValue<string>(out var declared) ? declared : null;
        var kind = value?.GetValueKind() ?? JsonValueKind.Null;
        if (property["const"] is JsonValue constant)
            return JsonNode.DeepEquals(constant, value) ? null : constant.ToJsonString();
        if (property["enum"] is JsonArray choices)
            return choices.Any(choice => JsonNode.DeepEquals(choice, value)) ? null : "um dos valores de candidates";
        switch (type)
        {
            case "integer":
                var minimum = property["minimum"]?.GetValue<long>();
                var maximum = property["maximum"]?.GetValue<long>();
                var range = minimum is not null && maximum is not null ? $"inteiro de {minimum} a {maximum}"
                    : minimum is not null ? $"inteiro ≥ {minimum}" : "inteiro";
                if (kind != JsonValueKind.Number || !value!.AsValue().TryGetValue<long>(out var number)) return range;
                return number < (minimum ?? long.MinValue) || number > (maximum ?? long.MaxValue) ? range : null;
            case "string":
                var format = property["format"] is JsonValue formatValue ? formatValue.GetValue<string>() : null;
                var expected = format == "uuid" ? "UUID devolvido por list_connections" : "texto";
                if (kind != JsonValueKind.String) return expected;
                var text = value!.GetValue<string>();
                if (format == "uuid" && !Guid.TryParseExact(text, "D", out _)) return expected;
                var minimumLength = property["minLength"]?.GetValue<int>() ?? 0;
                var maximumLength = property["maxLength"]?.GetValue<int>() ?? int.MaxValue;
                return text.Length < minimumLength ? "texto não vazio"
                    : text.Length > maximumLength ? string.Create(CultureInfo.InvariantCulture, $"texto de até {maximumLength} caracteres") : null;
            case "boolean":
                return kind is JsonValueKind.True or JsonValueKind.False ? null : "true ou false";
            case "array":
                var minimumItems = property["minItems"]?.GetValue<int>() ?? 0;
                var maximumItems = property["maxItems"]?.GetValue<int>() ?? int.MaxValue;
                var items = property["items"] as JsonObject;
                var noun = items?["type"] is JsonValue itemType && itemType.TryGetValue<string>(out var itemKind) && itemKind == "string" ? "textos" : "itens";
                var shape = maximumItems == int.MaxValue ? $"lista de {noun}"
                    : string.Create(CultureInfo.InvariantCulture, $"lista de {Math.Max(1, minimumItems)} a {maximumItems} {noun}");
                if (kind != JsonValueKind.Array) return shape;
                var list = value!.AsArray();
                if (list.Count < minimumItems || list.Count > maximumItems) return shape;
                return items is not null && list.Any(item => Violation(items, item) is not null) ? shape : null;
            case "object":
                return kind == JsonValueKind.Object ? null : "objeto";
            default:
                return null;
        }
    }

    /// <summary>Up to <see cref="MaximumCandidates"/> names, the most similar first (edit distance, then name).</summary>
    internal static IReadOnlyList<string> Closest(string requested, IEnumerable<string> names) =>
        [.. names.OrderBy(name => Distance(requested.ToLowerInvariant(), name.ToLowerInvariant()))
            .ThenBy(static name => name, StringComparer.Ordinal).Take(MaximumCandidates)];

    internal static int Distance(string left, string right)
    {
        var previous = new int[right.Length + 1];
        var current = new int[right.Length + 1];
        for (var j = 0; j <= right.Length; j++) previous[j] = j;
        for (var i = 1; i <= left.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= right.Length; j++)
                current[j] = Math.Min(Math.Min(current[j - 1], previous[j]) + 1, previous[j - 1] + (left[i - 1] == right[j - 1] ? 0 : 1));
            (previous, current) = (current, previous);
        }
        return previous[right.Length];
    }

    // The model's own text, bounded: an argument name is echoed so it can see which one to drop.
    private static string Echo(string text) => text.Length <= MaximumEchoLength ? text : text[..MaximumEchoLength] + "…";

    private static string Bounded(string hint) => hint.Length <= MaximumHintLength ? hint : hint[..(MaximumHintLength - 1)] + "…";

    private static bool IsTrue(JsonNode? node) => node is JsonValue value && value.GetValueKind() == JsonValueKind.True;

    private static int IntegerOf(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<int>(out var number) ? number : 0;

    internal static JsonObject? ParseObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { MaxDepth = 64 }) as JsonObject; }
        catch (JsonException) { return null; }
    }
}
