using System.Globalization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceQueryTools(WorkspaceService workspace)
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);

    internal async Task<(string Text, string Status)> CountAsync(ConnectionProfile profile, string database, string collection,
        string filter, bool useEstimatedCount, decimal? maxTimeMs, CancellationToken cancellationToken)
    {
        var request = new CollectionCountRequest(
            database,
            collection,
            useEstimatedCount ? "{}" : filter,
            useEstimatedCount,
            maxTimeMs is null ? null : decimal.ToInt32(maxTimeMs.Value));
        var result = await workspace.CountDocumentsAsync(profile, request, cancellationToken);
        var text = result.IsEstimated
            ? F("estimatedCount", result.Count.ToString("N0", CultureInfo.CurrentCulture), result.Duration.TotalMilliseconds.ToString("F0", CultureInfo.InvariantCulture))
            : F("exactCountResult", result.Count.ToString("N0", CultureInfo.CurrentCulture), result.Duration.TotalMilliseconds.ToString("F0", CultureInfo.InvariantCulture));
        var status = result.IsEstimated ? T("estimatedCountDone") : T("exactCountDone");
        return (text, status);
    }

    internal async Task<(string Text, string Status)> GetDistinctValuesAsync(ConnectionProfile profile, string database, string collection,
        string field, string filter, decimal? maximum, decimal? maxTimeMs, CancellationToken cancellationToken)
    {
        var request = new DistinctValuesRequest(
            database,
            collection,
            field,
            filter,
            decimal.ToInt32(maximum ?? 1_000),
            maxTimeMs is null ? null : decimal.ToInt32(maxTimeMs.Value));
        var result = await workspace.GetDistinctValuesAsync(profile, request, cancellationToken);
        var text = result.Values.Count == 0
            ? T("distinctNone")
            : string.Join(Environment.NewLine, result.Values);
        var status = F("distinctReturned", result.Values.Count, result.Duration.TotalMilliseconds.ToString("F0", CultureInfo.InvariantCulture)) +
            (result.IsTruncated ? T("limitReached") : string.Empty);
        return (text, status);
    }

    internal static MongoQuery CreateQuery(string database, string collection, string filter, string projection,
        string sort, decimal? limit, decimal? skip, string hint, decimal? maxTimeMs, string comment, decimal? batchSize, string collation)
    {
        return new MongoQuery(
            database,
            collection,
            filter,
            ProjectionJson: string.IsNullOrWhiteSpace(projection) ? null : projection,
            SortJson: string.IsNullOrWhiteSpace(sort) ? null : sort,
            Limit: decimal.ToInt32(limit ?? 100),
            Skip: decimal.ToInt32(skip ?? 0),
            HintJson: string.IsNullOrWhiteSpace(hint) ? null : hint,
            MaxTimeMs: maxTimeMs is null ? null : decimal.ToInt32(maxTimeMs.Value),
            Comment: string.IsNullOrWhiteSpace(comment) ? null : comment,
            BatchSize: batchSize is null ? null : decimal.ToInt32(batchSize.Value),
            CollationJson: string.IsNullOrWhiteSpace(collation) ? null : collation);
    }

    internal async Task ExportAsync(string path, string parameterName, IReadOnlyList<string> documents)
    {
        if (!string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(T("newJsonFileRequired"), parameterName);
        }
        if (!Path.IsPathFullyQualified(path))
            throw new ArgumentException(T("newJsonFileRequired"), parameterName);

        var destination = Path.GetFullPath(path);
        var content = QueryResultExportSerializer.Serialize(documents);
        await workspace.WriteNewTextExportAsync(destination, content);
    }
}
