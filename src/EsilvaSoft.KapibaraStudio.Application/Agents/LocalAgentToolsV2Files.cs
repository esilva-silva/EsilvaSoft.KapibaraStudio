using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Package 5 of kapibara-tools-v2, the workspace files. <c>read_file</c> is one <c>read_workspace_file</c> read (the
/// runtime read planned next to a workspace-file proposal); <c>propose_file_edit</c> is the v1 proposal with the attached
/// tab as the default target, the issues of <c>validate_query</c> on the proposed code and, when <c>old_text</c> does not
/// apply, the closest passage of the text the model may read; <c>create_workspace_file</c> is the v1 call. None writes
/// anything the v1 tools would not: every proposal and file still goes through the runtime and the user's review.
/// </summary>
internal sealed partial class LocalAgentToolV2Run
{
    private const int MaximumReadLines = 2000;
    private const int MaximumPassageChars = 200;

    private IEnumerable<LocalAgentV1Read> ReadFile()
    {
        if (!Has(ReadWorkspaceFile))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var path = Text("path")!;
        var start = Integer("startLine") ?? 1;
        var wanted = Integer("lines") ?? MaximumReadLines;
        yield return Read(ReadWorkspaceFile, new JsonObject { ["path"] = path, ["startLine"] = start, ["lines"] = wanted });
        if (Interrupted()) yield break;
        if (Succeeded() is not { } window)
        {
            Outcome = Fail(Last!.ErrorCode ?? "ExecutionFailed");
            yield break;
        }
        var lines = TextsOf(window["lines"]);
        var total = window["totalLines"] is JsonValue value && value.TryGetValue<int>(out var count) ? count : lines.Count;
        var shown = StringOf(window["path"]) ?? path;

        // Lines are sent as they are, without numbers, so old_text can be copied from them; startLine numbers the first.
        JsonObject Build(int kept) => new()
        {
            ["path"] = shown,
            ["startLine"] = start,
            ["totalLines"] = total,
            ["lines"] = Strings(lines.Take(kept)),
        };
        JsonObject? NextFor(int kept) => start - 1 + kept < total ? new JsonObject { ["path"] = path, ["startLine"] = start + kept } : null;
        var fitting = Largest(lines.Count, kept =>
            LocalAgentToolResponseV2.MessageBytes(Build(kept), kept < lines.Count, NextFor(kept)) <= _scope.MaximumBytes);
        if (fitting == 0 && lines.Count > 0)
        {
            Outcome = Fail(AgentToolValidation.ResultTooLarge);
            yield break;
        }
        Outcome = new(Build(fitting), Cut: fitting < lines.Count, Next: NextFor(fitting));
    }

    private IEnumerable<LocalAgentV1Read> ProposeFileEditV2()
    {
        if (!Has(ProposeFileEdit))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        var path = Text("path");
        var target = Text("target");
        var validate = _arguments["validate"] is not JsonValue flag || flag.GetValueKind() != JsonValueKind.False;
        if (path is null && target is null)
        {
            // The attached tab is the default target; without it there is nothing to edit but a path.
            if (!_scope.CanEditBuffer)
            {
                Outcome = Fail(AgentToolValidation.InvalidArguments,
                    "Não há aba anexada para editar. Informe path (relativo ao workspace) ou mostre o código na resposta.");
                yield break;
            }
            target = "active_buffer";
        }
        var edits = Edits();
        var newContent = Text("new_content");
        var v1 = target is not null ? new JsonObject { ["target"] = target } : new JsonObject { ["path"] = path };
        if (_arguments["edits"] is JsonNode editsNode) v1["edits"] = editsNode.DeepClone();
        if (newContent is not null) v1["new_content"] = newContent;
        yield return Read(ProposeFileEdit, v1);
        if (Interrupted()) yield break;
        var receipt = Succeeded();
        var failure = receipt is null ? Last!.ErrorCode ?? "ExecutionFailed" : null;

        // The text the model may read (the attached buffer, or the file through read_file's read), only when needed:
        // the closest passage of a failed edit, or the code to check after a registered one.
        var needsBase = failure == ProposalErrors.EditNotApplicable && edits is not null ||
            failure is null && validate && newContent is null && IsCode(path);
        string? baseText = null;
        if (needsBase && target is not null) baseText = Redacted(_scope.Buffer);
        else if (needsBase && Has(ReadWorkspaceFile))
        {
            yield return Read(ReadWorkspaceFile, new JsonObject { ["path"] = path, ["lines"] = MaximumReadLines });
            if (Interrupted()) yield break;
            if (Succeeded() is { } window && TextsOf(window["lines"]) is var lines &&
                window["totalLines"] is JsonValue total && total.TryGetValue<int>(out var count) && count == lines.Count)
                baseText = string.Join('\n', lines);
        }

        if (failure is not null)
        {
            Outcome = failure == ProposalErrors.EditNotApplicable && baseText is not null && Passage(baseText, edits!) is { } passage
                ? Fail(failure, passage.Hint, passage.Text is null ? null : [passage.Text])
                : Fail(failure, PathHint(failure, path));
            yield break;
        }

        var data = new JsonObject { ["status"] = "registered" };
        foreach (var key in (string[])["added", "removed", "hunks"])
            if (receipt![key] is JsonNode number) data[key] = number.DeepClone();
        var code = !validate || !IsCode(path) ? null
            : newContent ?? (baseText is null ? null : AgentToolFileProposal.ApplyProposalEdits(baseText, edits, null, out _));
        if (code is not null)
        {
            foreach (var read in CheckCode(code, null)) yield return read;
            if (Done) yield break;
            var issues = _issues!;
            JsonObject Build(int count)
            {
                var built = data.DeepClone().AsObject();
                built["issues"] = Issues(code, issues, count);
                if (count < issues.Count) built["issuesOmitted"] = issues.Count - count;
                if (!_checkedSchema && _fieldsReason is not null) built["fieldsReason"] = _fieldsReason;
                return built;
            }
            var kept = Largest(issues.Count, count => LocalAgentToolResponseV2.MessageBytes(Build(count), count < issues.Count, null) <= _scope.MaximumBytes);
            data = Build(kept);
            Outcome = new(data, Cut: kept < issues.Count);
            yield break;
        }
        Outcome = new(data);
    }

    private IEnumerable<LocalAgentV1Read> CreateWorkspaceFileV2()
    {
        if (!Has(CreateWorkspaceFile))
        {
            Outcome = Fail(AgentToolValidation.PermissionDenied);
            yield break;
        }
        yield return Read(CreateWorkspaceFile, new JsonObject { ["path"] = Text("path"), ["content"] = Text("content") });
        if (Interrupted()) yield break;
        Outcome = Succeeded() is { } created
            ? new(new JsonObject { ["status"] = StringOf(created["status"]) ?? "created", ["path"] = StringOf(created["path"]), ["bytes"] = created["bytes"]?.DeepClone() })
            : Fail(Last!.ErrorCode ?? "ExecutionFailed");
    }

    private List<(string OldText, string NewText)>? Edits() =>
        _arguments["edits"] is JsonArray edits
            ? [.. edits.OfType<JsonObject>().Select(static edit => (StringOf(edit["old_text"]) ?? "", StringOf(edit["new_text"]) ?? ""))]
            : null;

    // The attached tab is a query tab; a workspace file is checked only when it is a script the shell runs.
    private static bool IsCode(string? path) =>
        path is null || path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".mongodb", StringComparison.OrdinalIgnoreCase);

    private static string? Redacted(string? text)
    {
        try { return text is null ? null : AgentSecretRedaction.Redact(text) ?? ""; }
        catch (AgentRuntimeException) { return null; }
    }

    // A path error with the attached tab available points there: small models often derive a path from the tab's title.
    private string? PathHint(string code, string? path) =>
        path is not null && _scope.CanEditBuffer && code is ProposalErrors.NotFound or ProposalErrors.InvalidPath or
            ProposalErrors.OutsideWorkspace or ProposalErrors.NoWorkspace or ProposalErrors.TargetNotPermitted
            ? "Esse path não é um destino disponível. Para editar a aba anexada, omita path e target."
            : null;

    /// <summary>
    /// Why the edits do not apply, on the text the model may read: the first edit whose <c>old_text</c> appears more than
    /// once (repeat it with a neighbouring line) or not at all (the most similar passage of as many lines, up to 200
    /// characters, as the only candidate). Null when every edit applies there, so the cause is elsewhere.
    /// </summary>
    internal static (string Hint, string? Text)? Passage(string text, IReadOnlyList<(string OldText, string NewText)> edits)
    {
        var current = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        foreach (var (oldText, newText) in edits)
        {
            var wanted = oldText.Replace("\r\n", "\n", StringComparison.Ordinal);
            var first = current.IndexOf(wanted, StringComparison.Ordinal);
            if (first >= 0 && current.IndexOf(wanted, first + 1, StringComparison.Ordinal) >= 0)
                return ("old_text aparece mais de uma vez. Inclua uma linha vizinha para torná-lo único.", null);
            if (first < 0)
            {
                var closest = Closest(current, wanted);
                return closest is null
                    ? ("old_text não aparece no texto. Leia o arquivo com read_file e copie o trecho exato.", null)
                    : ("old_text não aparece assim. Copie o trecho exato de candidates, com espaços e quebras de linha.", closest);
            }
            current = string.Concat(current.AsSpan(0, first), newText.Replace("\r\n", "\n", StringComparison.Ordinal),
                current.AsSpan(first + wanted.Length));
        }
        return null;
    }

    // The window of as many lines as old_text with the most character bigrams in common (Dice), above a floor.
    private static string? Closest(string text, string wanted)
    {
        var lines = text.Split('\n');
        var size = Math.Max(1, wanted.TrimEnd('\n').Split('\n').Length);
        var target = Bigrams(wanted);
        if (target.Count == 0) return null;
        string? best = null;
        var bestScore = 0.4;
        for (var start = 0; start + size <= lines.Length; start++)
        {
            var candidate = string.Join('\n', lines, start, size);
            if (candidate.Trim().Length == 0) continue;
            var score = Dice(target, Bigrams(candidate));
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best is null ? null : best.Length <= MaximumPassageChars ? best : best[..MaximumPassageChars];
    }

    private static Dictionary<string, int> Bigrams(string text)
    {
        var folded = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var bigrams = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var index = 0; index + 1 < folded.Length; index++)
        {
            var bigram = folded.Substring(index, 2);
            bigrams[bigram] = bigrams.GetValueOrDefault(bigram) + 1;
        }
        return bigrams;
    }

    private static double Dice(Dictionary<string, int> left, Dictionary<string, int> right)
    {
        var common = left.Sum(pair => Math.Min(pair.Value, right.GetValueOrDefault(pair.Key)));
        return 2.0 * common / (left.Values.Sum() + right.Values.Sum());
    }

    private static List<string> TextsOf(JsonNode? node) =>
        node is JsonArray array ? [.. array.Select(StringOf).OfType<string>()] : [];
}
