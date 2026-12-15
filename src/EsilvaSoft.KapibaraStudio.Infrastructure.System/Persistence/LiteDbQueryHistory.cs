using EsilvaSoft.KapibaraStudio.Core;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class LiteDbQueryHistory(LiteDbWorkspaceAccess access)
{
    internal const string QueryHistoryCollectionName = "queryHistory";

    internal Task<IReadOnlyList<QueryHistoryEntry>> GetRecentAsync(Guid? profileId, int maximum = QueryHistoryReadPolicy.DefaultMaximum, CancellationToken cancellationToken = default)
    {
        QueryHistoryReadPolicy.ValidateMaximum(maximum);

        return access.RunAsync(() =>
        {
            var query = access.GetCollection<QueryHistoryDocument>(QueryHistoryCollectionName)
                .Query()
                .OrderByDescending(entry => entry.ExecutedAtUtc);
            if (profileId is not null)
            {
                query = query.Where(entry => entry.ProfileId == profileId);
            }

            return (IReadOnlyList<QueryHistoryEntry>)query
                .Limit(maximum)
                .ToEnumerable()
                .Select(ToDomain)
                .ToArray();
        }, cancellationToken);
    }

    internal Task SaveAsync(QueryHistoryEntry entry, CancellationToken cancellationToken = default)
    {
        entry.Validate();
        return access.RunAsync(() => access.GetCollection<QueryHistoryDocument>(QueryHistoryCollectionName).Upsert(FromDomain(entry)), cancellationToken);
    }

    // The former SpecifyKind(Utc) relabelled LiteDB's local-time value and shifted the instant by the machine offset.
    private static QueryHistoryEntry ToDomain(QueryHistoryDocument entry) =>
        new(entry.Id, entry.ProfileId, entry.Database, entry.Collection, entry.FilterJson, entry.ProjectionJson, entry.SortJson, entry.HintJson, entry.Limit, entry.Skip, entry.MaxTimeMs, LiteDbDates.ToUtcInstant(entry.ExecutedAtUtc), entry.Comment, entry.BatchSize, entry.CollationJson);

    private static QueryHistoryDocument FromDomain(QueryHistoryEntry entry) =>
        new()
        {
            Id = entry.Id,
            ProfileId = entry.ProfileId,
            Database = entry.Database,
            Collection = entry.Collection,
            FilterJson = entry.FilterJson,
            ProjectionJson = entry.ProjectionJson,
            SortJson = entry.SortJson,
            HintJson = entry.HintJson,
            Limit = entry.Limit,
            Skip = entry.Skip,
            MaxTimeMs = entry.MaxTimeMs,
            Comment = entry.Comment,
            BatchSize = entry.BatchSize,
            CollationJson = entry.CollationJson,
            ExecutedAtUtc = entry.ExecutedAt.UtcDateTime
        };
}
