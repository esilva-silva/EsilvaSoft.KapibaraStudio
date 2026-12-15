using EsilvaSoft.KapibaraStudio.Core;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class LiteDbSavedQueries(LiteDbWorkspaceAccess access)
{
    internal const string SavedQueriesCollectionName = "savedQueries";

    internal Task<IReadOnlyList<SavedQuery>> GetAllAsync(Guid? profileId, CancellationToken cancellationToken = default) =>
        access.RunAsync(() =>
        {
            var queries = access.GetCollection<SavedQueryDocument>(SavedQueriesCollectionName)
                .FindAll()
                .Where(query => query.ProfileId == profileId)
                .OrderByDescending(query => query.IsFavorite)
                .ThenBy(query => query.Name, StringComparer.OrdinalIgnoreCase)
                .Select(ToDomain)
                .ToArray();
            return (IReadOnlyList<SavedQuery>)queries;
        }, cancellationToken);

    internal Task SaveAsync(SavedQuery query, CancellationToken cancellationToken = default)
    {
        query.Validate();
        return access.RunAsync(() => access.GetCollection<SavedQueryDocument>(SavedQueriesCollectionName).Upsert(FromDomain(query)), cancellationToken);
    }

    internal Task DeleteSavedAsync(Guid id, CancellationToken cancellationToken = default) =>
        access.RunAsync(() => access.GetCollection<SavedQueryDocument>(SavedQueriesCollectionName).Delete(id), cancellationToken);

    private static SavedQuery ToDomain(SavedQueryDocument query) =>
        new(query.Id, query.Name, query.ProfileId, query.Database, query.Collection, query.FilterJson, query.ProjectionJson, query.SortJson, query.HintJson, query.Limit, query.Skip, query.MaxTimeMs, query.IsFavorite, new DateTimeOffset(new DateTime(query.UpdatedAtUtcTicks, DateTimeKind.Utc)), query.Comment, query.BatchSize, query.CollationJson);

    private static SavedQueryDocument FromDomain(SavedQuery query) =>
        new()
        {
            Id = query.Id,
            Name = query.Name,
            ProfileId = query.ProfileId,
            Database = query.Database,
            Collection = query.Collection,
            FilterJson = query.FilterJson,
            ProjectionJson = query.ProjectionJson,
            SortJson = query.SortJson,
            HintJson = query.HintJson,
            Limit = query.Limit,
            Skip = query.Skip,
            MaxTimeMs = query.MaxTimeMs,
            Comment = query.Comment,
            BatchSize = query.BatchSize,
            CollationJson = query.CollationJson,
            IsFavorite = query.IsFavorite,
            UpdatedAtUtcTicks = query.UpdatedAt.UtcDateTime.Ticks
        };
}
