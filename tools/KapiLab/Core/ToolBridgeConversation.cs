using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// One turn driven from outside (<c>samples tools-bridge</c>): the prompt, the announced tools and every tool answer are the
/// ones the session would produce for a v2 package, over synthetic data. The model's side is whoever writes the requests.
/// </summary>
internal sealed class ToolBridgeConversation
{
    private readonly IReadOnlyList<string> _plan;
    private readonly IReadOnlyList<string> _announced;
    private readonly ToolFormatMetadata _metadata;
    private readonly AgentQueryExecutionSnapshot? _execution;
    private readonly AgentTurnRequest _request;
    private readonly LocalAgentToolResponseOptions _options;
    private readonly bool _canEditBuffer;
    private readonly string _content;
    private readonly List<ModelChatMessage> _messages;
    private readonly int _maxToolCalls;
    private int _calls;
    private bool _corrected;
    private bool _ended;

    public ToolBridgeConversation(ToolBridgeRequest open, AgentModelProfile profile)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(profile);
        var domain = open.Domain ?? throw new InvalidDataException("open exige domain.");
        KapiSimFixture.RequireDatabase(domain.Database);
        if (domain.Collections is not { Length: > 0 }) throw new InvalidDataException("domain exige coleções.");
        if (open.Collection is { } name && domain.Collections.All(item => item.Name != name))
            throw new InvalidDataException("A coleção da aba não existe no domínio.");
        if (string.IsNullOrWhiteSpace(open.Message)) throw new InvalidDataException("open exige message.");

        var workspace = open.Buffer is null && open.Files is null ? null
            : new ToolFormatWorkspace(new Dictionary<string, string>(open.Files ?? [], StringComparer.Ordinal), open.Buffer);
        _metadata = new(domain, open.Collection) { Workspace = workspace };
        _execution = open.Execution is { } execution ? Capture(execution, domain, open.Collection) : null;
        _plan = Plan(open.Tools, open.Schema, workspace is not null);
        _announced = AgentToolCatalogV2.Announced([.. _plan], AgentToolCatalogV2.Implemented.Contains);
        _request = ToolFormatDatasetMetadata.MetadataRequest(_plan, _metadata, open.Message);
        _options = new(profile.MaxToolResultBytes, profile.AllowsToonToolResults, Preference(open.Format));
        _canEditBuffer = ToolFormatDataset.CanEditBuffer(_request, _announced);
        _content = LocalAgentPromptBuilder.BuildUserContent(open.Message, "", _request.Attachments) ?? throw new InvalidDataException("message inválida.");
        _messages = [new("system", ToolFormatDataset.SystemPromptFor(_request, _canEditBuffer, _announced)), new("user", _content)];
        _maxToolCalls = profile.MaxToolCallsPerTurn;
    }

    public ToolBridgeResponse Opened(string id) => new(id)
    {
        Tools = ToolFormatDatasetMetadata.MetadataTools(_announced), Announced = _announced, MaxToolCalls = _maxToolCalls, Messages = StepPrompt(),
    };

    public ToolBridgeResponse Call(ToolBridgeRequest call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (_ended) throw new InvalidDataException("A conversa já terminou.");
        if (string.IsNullOrEmpty(call.Tool)) throw new InvalidDataException("call exige tool.");
        var arguments = call.Arguments is { ValueKind: not JsonValueKind.Undefined } given ? given.GetRawText() : "{}";
        var written = call.Text + "<tool_call>{\"name\":" + JsonSerializer.Serialize(call.Tool) + ",\"arguments\":" + arguments + "}</tool_call>";
        if (!_announced.Contains(call.Tool, StringComparer.Ordinal))
        {
            // As the session: one correction for an invented name, none for a real tool outside the plan.
            if (_corrected || AgentToolCatalog.IsCatalogName(call.Tool)) return Refuse(call.Id, "OutsideTurnPlan");
            _corrected = true;
            return Answer(call.Id, written, LocalAgentToolResponseV2.UnknownTool(call.Tool, _announced, _options.MaximumBytes), "json", "error", false, null);
        }
        if (_calls >= _maxToolCalls) return Refuse(call.Id, "CallLimit");
        _calls++;
        _metadata.Workspace?.ClearLastText();
        var run = LocalAgentToolV2Run.Start(call.Tool, arguments, LocalAgentToolV2Scope.From(_request, _plan, _canEditBuffer, _options.MaximumBytes));
        foreach (var read in run.Reads)
            run.Last = ToolFormatDataset.Simulate(_request.TurnId, AgentToolCallId.New(), read.Name, read.ArgumentsJson, _execution, _metadata);
        var rendered = LocalAgentToolResponseV2.BuildComposed(call.Tool, arguments, run.Outcome!, _options);
        return Answer(call.Id, written, rendered.Text, rendered.Format == LocalAgentToolResultFormat.Toon ? "toon" : "json", rendered.Reason,
            rendered.Cut, _metadata.Workspace?.LastText);
    }

    private ToolBridgeResponse Refuse(string id, string reason)
    {
        _ended = true;
        return new(id) { Refused = reason };
    }

    private ToolBridgeResponse Answer(string id, string written, string content, string format, string reason, bool cut, string? proposed)
    {
        _messages.Add(new("assistant", written));
        _messages.Add(new("tool", content));
        return new(id)
        {
            Content = content, Format = format, Reason = reason, Cut = cut, ErrorCode = ErrorOf(content), Proposed = proposed, Messages = StepPrompt(),
        };
    }

    // The prompt of the next step, as LocalAgentPromptBuilder.BuildMessages: old results elided and the request repeated last.
    private List<ToolFormatDatasetMessage> StepPrompt()
    {
        List<ModelChatMessage> prompt = [.. LocalAgentPromptBuilder.CompactToolHistory(_messages)];
        if (prompt[^1].Role != "user") prompt.Add(new("user", _content));
        return [.. prompt.Select(message => new ToolFormatDatasetMessage(message.Role, message.Content))];
    }

    private static string? ErrorOf(string content) =>
        content.StartsWith("{\"ok\":false", StringComparison.Ordinal) ? JsonNode.Parse(content)?["error"]?["code"]?.GetValue<string>() : null;

    // The v1 sources of the wanted v2 tools, limited to what the data and the consents of this conversation allow.
    private static IReadOnlyList<string> Plan(string[]? tools, bool schema, bool workspace)
    {
        IReadOnlyList<string> available = [.. ToolFormatDatasetMetadata.MetadataPlan.Where(tool => schema || tool != AgentProductToolNames.GetCachedSchema),
            .. workspace ? ToolFormatDatasetFiles.FileSources : []];
        if (tools is null) return available;
        if (tools.FirstOrDefault(tool => !AgentToolCatalogV2.Implemented.Contains(tool)) is { } unknown)
            throw new InvalidDataException("Tool v2 desconhecida: " + unknown);
        var sources = tools.SelectMany(tool => AgentToolCatalogV2.Find(tool)!.Sources).ToHashSet(StringComparer.Ordinal);
        return [.. available.Where(sources.Contains)];
    }

    private static AgentToolResultFormat Preference(string? format) => format switch
    {
        null or "automatic" => AgentToolResultFormat.Automatic,
        "json" => AgentToolResultFormat.Json,
        "toon" => AgentToolResultFormat.Toon,
        _ => throw new InvalidDataException("format aceita automatic, json ou toon."),
    };

    private static AgentQueryExecutionSnapshot Capture(ToolBridgeExecution execution, KapiSimDomain domain, string? tab)
    {
        var collection = execution.Collection ?? tab ?? throw new InvalidDataException("execution exige collection sem aba conectada.");
        var origin = new AgentQueryOrigin(ToolFormatDataset.Id("kapi-sim-connection"), null, domain.Database, collection);
        return new(ToolFormatDataset.Id(domain.Database + collection), "kapi-sim-tab", ToolFormatDataset.CapturedAt, execution.Status ?? "Succeeded",
            execution.ErrorCode, execution.Log ?? "", execution.Errors ?? "", TimeSpan.FromMilliseconds(12), [origin],
            execution.Documents is { } documents ? [new AgentQueryResultSnapshot(origin, documents.Select(ToolFormatDataset.Captured), false)] : []);
    }
}
