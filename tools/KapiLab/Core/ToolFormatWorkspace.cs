using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The workspace reads of a kapibara-tools-v2 file call (read_workspace_file, propose_file_edit, create_workspace_file),
/// answered over synthetic files as the handlers answer after their gates: the default exclusions, the same redaction,
/// the same edit application (<see cref="AgentToolFileProposal.ApplyProposalEdits"/>) and line diff, and the same
/// receipts. Nothing is written: a proposal is only counted, and a created file only answered.
/// </summary>
internal sealed class ToolFormatWorkspace(IReadOnlyDictionary<string, string> files, string? buffer = null)
{
    private const int MaximumLines = 2000;

    /// <summary>The unsaved text of the attached tab (<see cref="ToolFormatMetadata.ActiveFileName"/>); null without one.</summary>
    public string? Buffer { get; } = buffer;

    public static bool Handles(string tool) => tool is ReadWorkspaceFile or ProposeFileEdit or CreateWorkspaceFile;

    public AgentToolResult Answer(AgentTurnId turn, AgentToolCallId call, string tool, JsonObject arguments) => tool switch
    {
        ReadWorkspaceFile => Read(turn, call, arguments),
        ProposeFileEdit => Propose(turn, call, arguments),
        _ => Create(turn, call, arguments),
    };

    private AgentToolResult Read(AgentTurnId turn, AgentToolCallId call, JsonObject arguments)
    {
        var path = Normalize(Text(arguments, "path"));
        var start = Integer(arguments, "startLine") ?? 1;
        var count = Integer(arguments, "lines") ?? MaximumLines;
        var (text, error, active) = Base(path);
        if (error is not null) return Failed(turn, call, error);
        var lines = Lines(AgentSecretRedaction.Redact(text) ?? "");
        var window = lines.Skip(start - 1).Take(count).Select(static line => (JsonNode?)line);
        return Succeeded(turn, call, new JsonObject
        {
            ["path"] = path, ["startLine"] = start, ["lines"] = new JsonArray([.. window]), ["totalLines"] = lines.Count, ["active"] = active,
        }.ToJsonString());
    }

    private AgentToolResult Propose(AgentTurnId turn, AgentToolCallId call, JsonObject arguments)
    {
        string? original;
        if (Text(arguments, "target") == "active_buffer")
        {
            if (Buffer is null) return Failed(turn, call, ProposalErrors.TargetUnavailable);
            original = Buffer;
        }
        else
        {
            var (text, error, _) = Base(Normalize(Text(arguments, "path")));
            if (error is not null) return Failed(turn, call, error);
            original = text;
        }
        var edits = (arguments["edits"] as JsonArray)?.OfType<JsonObject>()
            .Select(static edit => (Text(edit, "old_text") ?? "", Text(edit, "new_text") ?? "")).ToList();
        var redacted = AgentSecretRedaction.Redact(original) ?? "";
        var proposedRedacted = AgentToolFileProposal.ApplyProposalEdits(redacted, edits, Text(arguments, "new_content"), out var applyError);
        if (applyError is not null) return Failed(turn, call, applyError);
        var proposed = AgentToolFileProposal.MapRedactedChange(original!, redacted, proposedRedacted!);
        if (proposed is null || !LineDiff.TryCompute(original!, proposed, out var hunks) || hunks.Count == 0)
            return Failed(turn, call, ProposalErrors.EditNotApplicable);
        Proposals++;
        LastText = proposed;
        return Succeeded(turn, call, JsonSerializer.Serialize(new
        {
            status = "registered", proposalId = ToolFormatDataset.Id("proposta-" + proposed), added = hunks.Sum(static hunk => hunk.AddedLineCount),
            removed = hunks.Sum(static hunk => hunk.RemovedLineCount), hunks = hunks.Count,
        }, AgentToolValidation.SerializerOptions));
    }

    private AgentToolResult Create(AgentTurnId turn, AgentToolCallId call, JsonObject arguments)
    {
        var path = Normalize(Text(arguments, "path"));
        if (AgentWorkspaceExclusions.IsExcluded(path, AgentWorkspacePermissions.DefaultExclusions)) return Failed(turn, call, "InvalidPath");
        if (files.ContainsKey(path)) return Failed(turn, call, "FileAlreadyExists");
        LastText = Text(arguments, "content") ?? "";
        return Succeeded(turn, call, JsonSerializer.Serialize(new
        {
            status = "created", path, bytes = Encoding.UTF8.GetByteCount(Text(arguments, "content") ?? ""),
        }, AgentToolValidation.SerializerOptions));
    }

    /// <summary>Proposals registered so far: the dataset checks that a proposal example registered one.</summary>
    public int Proposals { get; private set; }

    /// <summary>The whole text of the last accepted proposal or created file: what a generator checks. Never sent to the model.</summary>
    public string? LastText { get; private set; }

    public void ClearLastText() => LastText = null;

    private (string? Text, string? Error, bool Active) Base(string path)
    {
        if (path.Length == 0 || path.Contains("..", StringComparison.Ordinal) || path.Contains(':', StringComparison.Ordinal))
            return (null, path.Contains("..", StringComparison.Ordinal) ? ProposalErrors.OutsideWorkspace : ProposalErrors.InvalidPath, false);
        if (AgentWorkspaceExclusions.IsExcluded(path, AgentWorkspacePermissions.DefaultExclusions)) return (null, ProposalErrors.Excluded, false);
        if (Buffer is not null && path == ToolFormatMetadata.ActiveFileName) return (Buffer, null, true);
        return files.TryGetValue(path, out var text) ? (text, null, false) : (null, ProposalErrors.NotFound, false);
    }

    // As the handler: CRLF/LF/CR, and a trailing line break does not make an extra line.
    private static List<string> Lines(string text)
    {
        if (text.Length == 0) return [];
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n').ToList();
        if (lines.Count > 1 && lines[^1].Length == 0) lines.RemoveAt(lines.Count - 1);
        return lines;
    }

    private static string Normalize(string? path)
    {
        var normalized = (path ?? "").Replace('\\', '/');
        while (normalized.StartsWith("./", StringComparison.Ordinal)) normalized = normalized[2..];
        return normalized;
    }

    private static string? Text(JsonObject arguments, string key) =>
        arguments[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static int? Integer(JsonObject arguments, string key) =>
        arguments[key] is JsonValue value && value.TryGetValue<int>(out var number) ? number : null;

    private static AgentToolResult Succeeded(AgentTurnId turn, AgentToolCallId call, string data) =>
        new(default, turn, call, AgentToolResultStatus.Succeeded, data);

    private static AgentToolResult Failed(AgentTurnId turn, AgentToolCallId call, string code) =>
        new(default, turn, call, AgentToolResultStatus.Failed, ErrorCode: code);
}
