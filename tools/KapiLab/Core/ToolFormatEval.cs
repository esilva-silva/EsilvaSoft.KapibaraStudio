using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// Replays the v2 tool-format dataset against a real local model through the product's own agent loop
/// (<see cref="LocalAgentProvider"/> and its session: prompt, sampling, reasoning, parser, corrections and v2 rendering).
/// Only the tool side is simulated: get_query_results/get_query_diagnostics answer from the example's synthetic captured
/// execution with the handler's own argument check, and the v1 metadata reads of a kapibara-tools-v2 call answer from the
/// example's synthetic tab and domain (<see cref="ToolFormatMetadata"/>), so no MongoDB, grant or user data is involved. The
/// contract, the TOON permission, the byte ceiling and the tool catalog of the example are pinned by the evaluation
/// (<see cref="LocalAgentToolResultOverride"/>), because the profile plan of the product depends on installed packages and
/// memory, not on what is being measured. A v2 metadata call is scored as the call the model made (the composed answer the
/// session rendered), never as the v1 reads it was made of.
/// </summary>
internal static partial class ToolFormatEval
{
    internal const string ReportSchema = "kapilab-tool-format-eval-v1";
    private const string Results = AgentProductToolNames.GetQueryResults;
    private const string Diagnostics = AgentProductToolNames.GetQueryDiagnostics;
    internal static readonly IReadOnlyList<string> RegistryTools = [.. ToolFormatDatasetMetadata.MetadataPlan, .. ToolFormatDatasetFiles.FileSources];
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>
    /// Cases to run, in dataset order. Under v1 there is no TOON, so only the automatic member of each pair runs (the paired
    /// one would repeat the same question with the same message). Every example runs there with the v1 catalog: the model
    /// calls get_query_results or the metadata tools directly, answered from the same synthetic capture and tab.
    /// </summary>
    internal static IReadOnlyList<ToolFormatCase> Select(IReadOnlyList<ToolFormatCase> cases, bool toolResultsV2, string? task,
        string? variant, int? limit, string? split = null)
    {
        ArgumentNullException.ThrowIfNull(cases);
        IEnumerable<ToolFormatCase> selected = cases;
        // v1 messages have no TOON; the same questions run with the v1 catalog (the bake-off compares the same cases).
        if (!toolResultsV2) selected = selected.Where(item => item.Record.Variant == "automatic");
        if (!string.IsNullOrEmpty(task)) selected = selected.Where(item => item.Record.Task == task);
        if (!string.IsNullOrEmpty(variant) && variant != "all") selected = selected.Where(item => item.Record.Variant == variant);
        if (!string.IsNullOrEmpty(split) && split != "all") selected = selected.Where(item => item.Record.Split == split);
        if (limit is { } maximum) selected = selected.Take(maximum);
        return [.. selected];
    }

    /// <summary>The cases an interrupted round has not measured yet, in order (<c>--resume</c>).</summary>
    internal static IReadOnlyList<ToolFormatCase> Pending(IReadOnlyList<ToolFormatCase> cases, IReadOnlyList<ToolFormatEvalCaseResult> finished)
    {
        ArgumentNullException.ThrowIfNull(cases);
        ArgumentNullException.ThrowIfNull(finished);
        var done = finished.Select(result => result.Id).ToHashSet(StringComparer.Ordinal);
        if (!done.IsSubsetOf(cases.Select(item => item.Record.Id)))
            throw new InvalidDataException("Os casos gravados não são desta seleção; rode sem --resume.");
        return [.. cases.Where(item => !done.Contains(item.Record.Id))];
    }

    /// <summary>The product's local agent provider, with the evaluation's tool-message policy and an announce-only registry.</summary>
    internal static LocalAgentProvider Provider(ILocalAiModelService models, IAutocompleteService settings, bool toolResultsV2,
        AgentModelProfile profile, IAutocompleteDiagnostics diagnostics) =>
        new(models, settings, new ToolFormatAnnounceOnlyRegistry(), diagnostics: diagnostics)
        {
            ToolResultOverride = new(toolResultsV2, toolResultsV2 && profile.AllowsToonToolResults, profile.MaxToolResultBytes),
        };

    /// <summary>The turn request of a case: the same plan, system prompt and user message the dataset was rendered with.</summary>
    internal static AgentTurnRequest Request(ToolFormatCase item, AgentTurnId turn, int? seed, bool? thinking)
    {
        ArgumentNullException.ThrowIfNull(item);
        // The very request the dataset was rendered with (plan, permissions, tab and attachment), for this turn.
        return ToolFormatDatasetMetadata.MetadataRequest(item.PlanTools, item.Metadata, item.UserMessage) with
        {
            TurnId = turn,
            Reasoning = thinking is { } enabled ? new AgentReasoningOptions(enabled) : null,
            SamplingSeed = seed,
        };
    }

    /// <summary>Error code of a case that did not end before <c>--case-timeout</c>.</summary>
    internal const string TimeoutCode = "LabCaseTimeout";
    internal const string CaseExceptionPrefix = "LabCaseException:";

    /// <summary>Runs one case in a fresh session and scores the final answer against the example's expected value.</summary>
    internal static async Task<ToolFormatEvalCaseResult> RunCaseAsync(LocalAgentProvider provider, ToolFormatEvalSettings settings,
        ToolFormatEvalDiagnostics diagnostics, ToolFormatCase item, bool toolResultsV2, AgentModelProfile profile, int? seed, bool? thinking,
        TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(diagnostics);
        ArgumentNullException.ThrowIfNull(item);
        var preference = toolResultsV2 ? item.Preference : AgentToolResultFormat.Automatic;
        settings.Settings = settings.Base with { AgentToolResultFormat = preference };
        var render = new LocalAgentToolResponseOptions(profile.MaxToolResultBytes, toolResultsV2 && profile.AllowsToonToolResults, preference);
        var turn = AgentTurnId.New();
        var calls = new List<ToolFormatEvalCall>();
        var answer = new StringBuilder();
        string? errorCode = null;
        string? rejection = null;
        JsonObject? offered = null;
        diagnostics.Clear();
        // The catalog of the example; a v2 metadata call is recorded from the answer the session composed for it.
        var toolsV2 = toolResultsV2 && item.Record.ToolContract == AgentToolContracts.V2;
        void Composed(string tool, string? arguments, LocalAgentToolResponse rendered)
        {
            bool? followed = offered is null ? null : SameJson(arguments, offered);
            offered = rendered.Message?["next"] as JsonObject;
            var error = rendered.Message?["error"]?["code"]?.GetValue<string>() ?? ErrorOf(rendered.Text);
            calls.Add(new(tool, arguments, error is null ? "Succeeded" : "Failed", error,
                rendered.Format == LocalAgentToolResultFormat.Toon ? "toon" : "json", rendered.Reason, rendered.Cut, offered is not null, followed));
        }
        provider.ToolResultOverride = (provider.ToolResultOverride ?? new()) with
        {
            ToolsV2 = toolsV2,
            ComposedObserver = toolsV2 ? Composed : null,
        };
        var watch = Stopwatch.StartNew();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        await using var session = await provider.CreateSessionAsync(new(LocalAgentProvider.Id), deadline.Token).ConfigureAwait(false);
        try
        {
            await foreach (var evt in session.RunTurnAsync(Request(item, turn, seed, thinking), deadline.Token).ConfigureAwait(false))
            {
                switch (evt.Kind)
                {
                    case AgentEventKind.MessageStarted:
                        // Only the last message of the turn is the answer; text before a tool call is not.
                        answer.Clear();
                        break;
                    case AgentEventKind.MessageDelta when evt.Text is not null:
                        answer.Append(evt.Text);
                        break;
                    case AgentEventKind.ToolRequested when evt.ToolName is not null && evt.ToolCallId is { } callId && toolsV2:
                        // Under the v2 catalog every tool of these plans is composed: a dispatched name is a v1 read of a v2
                        // call (an unannounced name is never dispatched). It is answered, not scored.
                        await session.SubmitToolResultAsync(ToolFormatDataset.Simulate(turn, callId, evt.ToolName, evt.ArgumentsJson,
                            item.Execution, item.Metadata), deadline.Token).ConfigureAwait(false);
                        break;
                    case AgentEventKind.ToolRequested when evt.ToolName is not null && evt.ToolCallId is { } callId:
                        var result = ToolFormatDataset.Simulate(turn, callId, evt.ToolName, evt.ArgumentsJson, item.Execution, item.Metadata);
                        bool? followed = offered is null ? null : SameJson(evt.ArgumentsJson, offered);
                        var format = "v1";
                        string? reason = null;
                        var cut = false;
                        offered = null;
                        if (toolResultsV2)
                        {
                            // The session renders the same message from the same inputs; this copy only reads its next.
                            var rendered = LocalAgentToolResponseV2.Build(evt.ToolName, evt.ArgumentsJson, result, render);
                            offered = rendered.Message?["next"] as JsonObject;
                            (format, reason, cut) = (rendered.Format == LocalAgentToolResultFormat.Toon ? "toon" : "json", rendered.Reason, rendered.Cut);
                        }
                        calls.Add(new(evt.ToolName, evt.ArgumentsJson, result.Status.ToString(), result.ErrorCode, format, reason, cut,
                            offered is not null, followed));
                        await session.SubmitToolResultAsync(result, deadline.Token).ConfigureAwait(false);
                        break;
                    case AgentEventKind.AgentError:
                        errorCode ??= evt.Text ?? "AgentError";
                        rejection ??= evt.ToolCallRejection?.ToString();
                        break;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            errorCode ??= TimeoutCode;
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException or IOException or ArgumentException)
        {
            // One bad case must not cost the round (hours of GPU): it fails with the exception's type, or as a timeout when the
            // deadline had passed, since the native generation can end long after it and leave the session's turn closed.
            errorCode ??= deadline.IsCancellationRequested ? TimeoutCode : CaseExceptionPrefix + exception.GetType().Name;
        }
        watch.Stop();
        // The session ends a cancelled turn quietly instead of throwing; a case cut by the deadline is a timeout, not an answer.
        if (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested) errorCode ??= TimeoutCode;
        var text = answer.ToString().Trim();
        var matched = errorCode is null && Matches(item.Record.Expected, text);
        var record = item.Record;
        return new(record.Id, record.Pair, record.Task, record.Variant, toolResultsV2 ? record.Format : "v1",
            preference.ToString().ToLowerInvariant(), matched, matched, errorCode, rejection, text, record.Expected, calls,
            diagnostics.UnknownToolCorrections, record.ToolCalls, Math.Round(watch.Elapsed.TotalMilliseconds, 1))
        {
            Normalizations = diagnostics.Normalizations,
            InvalidFormatCorrections = diagnostics.InvalidFormatCorrections,
        };
    }

    /// <summary>
    /// The answer check of <see cref="ToolFormatDatasetExpected"/>: <c>contains</c>, <c>all</c> and <c>any</c> ignore case; <c>number</c>
    /// accepts the value written in pt-BR (<c>1.234,56</c>) or invariant (<c>1234.56</c>) anywhere in the answer.
    /// </summary>
    internal static bool Matches(ToolFormatDatasetExpected expected, string answer)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(answer);
        switch (expected.Match)
        {
            case "contains":
                return answer.Contains(expected.Value, StringComparison.OrdinalIgnoreCase);
            case "all":
                return expected.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .All(part => answer.Contains(part, StringComparison.OrdinalIgnoreCase));
            case "any":
                return expected.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(part => answer.Contains(part, StringComparison.OrdinalIgnoreCase));
            case "number":
                if (!decimal.TryParse(expected.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var target)) return false;
                foreach (Match match in NumberPattern().Matches(answer))
                {
                    var token = match.Value;
                    if (decimal.TryParse(token, NumberStyles.Number, PtBr, out var local) && local == target) return true;
                    if (decimal.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariant) && invariant == target) return true;
                }
                return false;
            default:
                return false;
        }
    }

    internal static ToolFormatEvalSummary Summarize(IReadOnlyList<ToolFormatEvalCaseResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        static ToolFormatEvalGroup Group(IEnumerable<ToolFormatEvalCaseResult> items)
        {
            var list = items.ToList();
            var passed = list.Count(item => item.Passed);
            return new(list.Count, passed, Rate(passed, list.Count));
        }
        var pairs = results.GroupBy(item => item.Pair).Select(group => group.ToList())
            .Where(group => group.Count == 2 && group.Select(item => item.Format).Order(StringComparer.Ordinal).SequenceEqual(["json", "toon"]))
            .Select(group => (Json: group.Single(item => item.Format == "json").Passed, Toon: group.Single(item => item.Format == "toon").Passed))
            .ToList();
        var calls = results.SelectMany(item => item.ToolCalls).ToList();
        // A recovery: a failed call later followed, in the same case, by a call that succeeded.
        var attempted = results.Where(item => item.ToolCalls.Any(call => call.Status != "Succeeded") || item.UnknownToolCorrections > 0).ToList();
        var recovered = attempted.Count(item =>
        {
            var firstFailure = item.ToolCalls.ToList().FindIndex(call => call.Status != "Succeeded");
            return item.ToolCalls.Skip(firstFailure < 0 ? 0 : firstFailure + 1).Any(call => call.Status == "Succeeded");
        });
        return new(results.Count, results.Count(item => item.Passed), Rate(results.Count(item => item.Passed), results.Count),
            results.GroupBy(item => item.Format).OrderBy(group => group.Key, StringComparer.Ordinal).ToDictionary(group => group.Key, Group),
            results.GroupBy(item => item.Task).OrderBy(group => group.Key, StringComparer.Ordinal).ToDictionary(group => group.Key, Group),
            new(pairs.Count, pairs.Count(pair => pair.Json && pair.Toon), pairs.Count(pair => pair.Json && !pair.Toon),
                pairs.Count(pair => !pair.Json && pair.Toon), pairs.Count(pair => !pair.Json && !pair.Toon)),
            calls.Count(call => call.OfferedNext), calls.Count(call => call.FollowedNext == true),
            attempted.Count, recovered, results.Sum(item => item.UnknownToolCorrections), results.Count(item => item.ErrorCode is not null),
            Mean(results.Select(item => (double)item.ToolCalls.Count)), Mean(results.Select(item => (double)item.ReferenceToolCalls)),
            Mean(results.Select(item => item.DurationMs)))
        {
            Normalizations = results.Sum(item => item.Normalizations),
            InvalidFormatCorrections = results.Sum(item => item.InvalidFormatCorrections),
        };
    }

    private static double Rate(int passed, int total) => total == 0 ? 0 : Math.Round((double)passed / total, 4);

    private static double Mean(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? 0 : Math.Round(list.Average(), 2);
    }

    // A message cut to its error envelope still says the code.
    private static string? ErrorOf(string text)
    {
        try { return JsonNode.Parse(text)?["error"]?["code"]?.GetValue<string>(); }
        catch (JsonException) { return null; }
    }

    private static bool SameJson(string? arguments, JsonObject offered)
    {
        try { return arguments is not null && JsonNode.DeepEquals(JsonNode.Parse(arguments), offered); }
        catch (JsonException) { return false; }
    }

    [GeneratedRegex(@"-?\d{1,3}(?:\.\d{3})+(?:,\d+)?|-?\d+(?:[.,]\d+)?")]
    private static partial Regex NumberPattern();
}
