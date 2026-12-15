using System.Globalization;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceServerDiagnostics(WorkspaceService workspace)
{
    private readonly ActivityRefreshBudget _activityRefreshBudget = new();

    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);

    internal bool TryBeginRefresh(Guid profileId, out TimeSpan remaining) =>
        _activityRefreshBudget.TryBegin(profileId, DateTimeOffset.UtcNow, out remaining);

    internal async Task<(CurrentActivitySnapshot? Snapshot, string? ErrorKey)> ReadActivityAsync(
        ConnectionProfile profile, CancellationToken cancellationToken)
    {
        string operations;
        CurrentActivitySnapshot snapshot;
        try
        {
            operations = await workspace.GetCurrentOperationsAsync(profile, cancellationToken);
            snapshot = CurrentActivitySnapshot.Parse(operations);
        }
        catch (AdministrationReadException exception)
        {
            return (null, exception.Failure == AdministrationReadFailure.PermissionDenied
                ? "activityPermissionDenied" : "activityUnavailable");
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or NotSupportedException)
        {
            return (null, "activityUnavailable");
        }
        return (snapshot, null);
    }

    internal static string FormatCurrentActivity(
        CurrentActivitySnapshot snapshot,
        string commentFilter,
        DateTimeOffset observedAt)
    {
        var filterTag = CurrentActivitySnapshot.CommentTag(commentFilter);
        var entries = filterTag is null ? snapshot.Entries
            : snapshot.Entries.Where(entry => entry.CommentTag == filterTag).ToArray();
        var lines = new List<string>
        {
            F("activitySourceTime", snapshot.Source, observedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.CurrentCulture)),
            F("activityEntryCount", entries.Count),
            T("activityScopeNote")
        };
        if (snapshot.LimitReached)
            lines.Add(T("activityTruncated"));
        if (filterTag is not null)
            lines.Add(F("activityCommentFilterTag", filterTag));
        if (entries.Count == 0)
            lines.Add(T("activityNoEntries"));

        foreach (var entry in entries)
        {
            lines.Add(string.Join(" | ", new[]
            {
                entry.Kind == "idleSession" ? T("activityIdleSession") : T("activityOperation"),
                entry.OperationId is null ? null : "opid=" + entry.OperationId.Value.ToString(CultureInfo.InvariantCulture),
                entry.Host is null ? null : "host=" + entry.Host,
                entry.Operation is null ? null : "op=" + entry.Operation,
                entry.Namespace is null ? null : "ns=" + entry.Namespace,
                entry.SecondsRunning is null ? null : "s=" + entry.SecondsRunning.Value.ToString(CultureInfo.InvariantCulture),
                entry.WaitingForLock is null ? null : "waitingForLock=" + entry.WaitingForLock.Value.ToString(),
                entry.Locks is null ? null : "locks=" + entry.Locks,
                entry.SessionTag is null ? null : "session#" + entry.SessionTag,
                entry.CommentTag is null ? null : "comment#" + entry.CommentTag
            }.Where(part => part is not null)));
        }

        return string.Join(Environment.NewLine, lines);
    }

    internal string LoadMetricHistory(ConnectionProfile profile)
    {
        var samples = workspace.MetricHistory.GetSnapshot(profile.Id, profile.SourceGenerationId);
        return samples.Count == 0 ? T("metricHistoryEmpty")
            : T("metricHistoryIntroduction") + Environment.NewLine + Environment.NewLine
                + string.Join(Environment.NewLine, samples.Select(FormatMetricSample));
    }

    private static string FormatMetricSample(AdministrationMetricSample sample)
    {
        var source = sample.Source switch
        {
            AdministrationMetricSource.ServerStatus => "serverStatus",
            AdministrationMetricSource.Topology => "topology",
            AdministrationMetricSource.DatabaseStats => "databaseStats",
            AdministrationMetricSource.CollectionStats => "collectionStats",
            AdministrationMetricSource.ExactCount => "metricExactCount",
            AdministrationMetricSource.FilteredExactCount => "metricFilteredExactCount",
            AdministrationMetricSource.EstimatedCount => "metricEstimatedCount",
            _ => "metricHistory"
        };
        var namespaceLabel = sample.Database is null ? string.Empty
            : " — " + sample.Database + (sample.Collection is null ? string.Empty : "." + sample.Collection);
        var values = sample.Metrics.Count == 0
            ? T("metricNoNumericValues")
            : string.Join(", ", sample.Metrics.Select(metric => metric.Name + "="
                + metric.Value.ToString("G", CultureInfo.InvariantCulture)));
        return sample.ObservedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.CurrentCulture)
            + " | " + T(source) + namespaceLabel + " | " + values;
    }
}
