using System.Globalization;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceIndexDiagnostics(WorkspaceService workspace)
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);

    internal async Task<(string Text, int Available)?> ReadAsync(
        ConnectionProfile profile, string database, string collection, Func<bool> isCurrent, CancellationToken cancellationToken)
    {
        IReadOnlyList<string>? indexes = null;
        IReadOnlyList<string>? usage = null;
        string? collectionStats = null;
        string? indexError = null;
        string? usageError = null;
        string? sizeError = null;
        string? currentOperations = null;
        string? buildError = null;
        DateTimeOffset? indexCapturedAt = null;
        DateTimeOffset? usageCapturedAt = null;
        DateTimeOffset? sizeCapturedAt = null;
        DateTimeOffset? buildCapturedAt = null;

        try
        {
            indexes = await workspace.GetIndexesAsync(profile, database, collection, cancellationToken);
            indexCapturedAt = DateTimeOffset.UtcNow;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            indexError = DesktopOperationErrorMessages.Describe(exception);
        }

        try
        {
            usage = await workspace.GetIndexUsageStatsAsync(profile, database, collection, cancellationToken);
            usageCapturedAt = DateTimeOffset.UtcNow;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            usageError = DesktopOperationErrorMessages.Describe(exception);
        }

        try
        {
            collectionStats = await workspace.GetCollectionStatsAsync(profile, database, collection, cancellationToken);
            sizeCapturedAt = DateTimeOffset.UtcNow;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            sizeError = DesktopOperationErrorMessages.Describe(exception);
        }

        try
        {
            currentOperations = await workspace.GetCurrentOperationsAsync(profile, cancellationToken);
            buildCapturedAt = DateTimeOffset.UtcNow;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            buildError = DesktopOperationErrorMessages.Describe(exception);
        }

        if (!isCurrent()) return null;

        var text = FormatIndexDiagnostics(database, collection, indexes, indexCapturedAt, indexError,
            usage, usageCapturedAt, usageError, collectionStats, sizeCapturedAt, sizeError,
            currentOperations, buildCapturedAt, buildError);
        var available = (indexes is null ? 0 : 1) + (usage is null ? 0 : 1)
            + (collectionStats is null ? 0 : 1) + (currentOperations is null ? 0 : 1);
        return (text, available);
    }

    private string FormatIndexDiagnostics(
        string database,
        string collection,
        IReadOnlyList<string>? indexes,
        DateTimeOffset? indexCapturedAt,
        string? indexError,
        IReadOnlyList<string>? usage,
        DateTimeOffset? usageCapturedAt,
        string? usageError,
        string? collectionStats,
        DateTimeOffset? sizeCapturedAt,
        string? sizeError,
        string? currentOperations,
        DateTimeOffset? buildCapturedAt,
        string? buildError)
    {
        var lines = new List<string>
        {
            F("indexDiagnosticsTarget", database, collection),
            string.Empty,
            T("indexDiagnosticsUsageHeader"),
            F("indexDiagnosticsSourceTime", "$indexStats", FormatTimestamp(usageCapturedAt))
        };
        if (usageError is not null) lines.Add(F("indexDiagnosticsUnavailable", usageError));
        else if (usage is null || usage.Count == 0) lines.Add(T("noIndexStats"));
        else lines.AddRange(usage.Select(FormatIndexUsageRow));

        lines.Add(string.Empty);
        lines.Add(T("indexDiagnosticsSizeHeader"));
        lines.Add(F("indexDiagnosticsSourceTime", "collStats.indexSizes (bytes)", FormatTimestamp(sizeCapturedAt)));
        if (sizeError is not null) lines.Add(F("indexDiagnosticsUnavailable", sizeError));
        else if (collectionStats is null) lines.Add(T("indexDiagnosticsNoSize"));
        else lines.AddRange(FormatIndexSizes(collectionStats));

        lines.Add(string.Empty);
        lines.Add(T("indexDiagnosticsBuildHeader"));
        lines.Add(F("indexDiagnosticsSourceTime", "currentOp", FormatTimestamp(buildCapturedAt)));
        if (buildError is not null) lines.Add(F("indexDiagnosticsUnavailable", buildError));
        else if (currentOperations is null) lines.Add(T("indexDiagnosticsNoBuildData"));
        else
        {
            try
            {
                var builds = IndexBuildProgressParser.Parse(currentOperations, database, collection);
                lines.Add(builds.Count == 0
                    ? T("indexDiagnosticsNoBuildObserved")
                    : string.Join(Environment.NewLine, builds.Select(FormatIndexBuildProgress)));
            }
            catch (JsonException)
            {
                lines.Add(T("indexDiagnosticsInvalidBuildData"));
            }
        }

        lines.Add(string.Empty);
        lines.Add(T("indexDiagnosticsRedundancyHeader"));
        lines.Add(F("indexDiagnosticsSourceTime", T("indexesOnServer"), FormatTimestamp(indexCapturedAt)));
        if (indexError is not null) lines.Add(F("indexDiagnosticsUnavailable", indexError));
        else if (indexes is null) lines.Add(T("indexDiagnosticsNoDefinitions"));
        else
        {
            var findings = IndexRedundancyAnalyzer.Analyze(indexes);
            lines.Add(findings.Count == 0
                ? T("indexDiagnosticsNoCandidates")
                : string.Join(Environment.NewLine, findings.Select(finding => F("indexDiagnosticsCandidate", finding.CandidateIndex, finding.CoveringIndex, T("indexDiagnosticsCandidateEvidence")))));
        }

        lines.Add(string.Empty);
        lines.Add(T("indexDiagnosticsLimits"));
        return string.Join(Environment.NewLine, lines);
    }

    private string FormatIndexBuildProgress(IndexBuildProgress build)
    {
        var name = build.IndexNames.Count == 0 ? T("unknown") : string.Join(", ", build.IndexNames);
        var progress = build.Done is not null && build.Total is not null
            ? F("indexDiagnosticsBuildProgress", build.Done, build.Total)
            : T("indexDiagnosticsBuildProgressUnknown");
        var quorum = build.CommitQuorumWasSpecified
            ? F("indexDiagnosticsBuildQuorum", build.ObservedCommitQuorum ?? T("unknown"))
            : T("indexDiagnosticsBuildQuorumUnobserved");
        var phase = string.IsNullOrWhiteSpace(build.Message) ? T("unknown") : build.Message;
        return F("indexDiagnosticsBuildRow", name, phase, progress, quorum);
    }

    private string FormatIndexUsageRow(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return T("indexDiagnosticsMalformedRow");
            var name = ReadString(root, "name") ?? T("unknown");
            var host = ReadString(root, "host") ?? T("unknown");
            var accesses = root.TryGetProperty("accesses", out var accessesValue) ? accessesValue : default;
            var operations = accesses.ValueKind == JsonValueKind.Object && accesses.TryGetProperty("ops", out var ops) ? FormatExtendedScalar(ops) : T("unknown");
            var since = accesses.ValueKind == JsonValueKind.Object && accesses.TryGetProperty("since", out var sinceValue) ? FormatExtendedScalar(sinceValue) : T("unknown");
            return F("indexDiagnosticsUsageRow", name, operations, since, host);
        }
        catch (JsonException)
        {
            return T("indexDiagnosticsMalformedRow");
        }
    }

    private static string[] FormatIndexSizes(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("indexSizes", out var sizes) || sizes.ValueKind != JsonValueKind.Object)
                return [T("indexDiagnosticsNoSize")];
            var rows = sizes.EnumerateObject()
                .Select(property => F("indexDiagnosticsSizeRow", property.Name, FormatExtendedScalar(property.Value)))
                .ToArray();
            return rows.Length == 0 ? [T("indexDiagnosticsNoSize")] : rows;
        }
        catch (JsonException)
        {
            return [T("indexDiagnosticsInvalidStats")];
        }
    }

    private static string? ReadString(JsonElement root, string property) =>
        root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string FormatExtendedScalar(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var wrapper in new[] { "$numberLong", "$numberInt", "$numberDouble", "$numberDecimal" })
            {
                if (value.TryGetProperty(wrapper, out var wrapped)) return wrapped.ToString();
            }
            if (value.TryGetProperty("$date", out var date))
            {
                if (date.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(date.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
                    return parsed.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
                if (date.ValueKind == JsonValueKind.Object && date.TryGetProperty("$numberLong", out var milliseconds)
                    && long.TryParse(milliseconds.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var unixMilliseconds))
                {
                    try { return DateTimeOffset.FromUnixTimeMilliseconds(unixMilliseconds).ToString("O", CultureInfo.InvariantCulture); }
                    catch (ArgumentOutOfRangeException) { }
                }
            }
        }
        return value.ToString();
    }

    private static string FormatTimestamp(DateTimeOffset? timestamp) =>
        timestamp?.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture) ?? "—";
}
