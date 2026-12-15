using EsilvaSoft.KapibaraStudio.Core;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class LiteDbAudit(LiteDbWorkspaceAccess access)
{
    internal const string AuditCollectionName = "auditEvents";

    internal Task<IReadOnlyList<AuditEntry>> GetRecentAuditAsync(int maximum = 100, CancellationToken cancellationToken = default)
    {
        if (maximum is < 1 or > 500)
        {
            throw new ArgumentOutOfRangeException(nameof(maximum), "A auditoria deve conter entre 1 e 500 itens.");
        }

        return access.RunAsync(() =>
        {
            var entries = access.GetCollection<AuditEntryDocument>(AuditCollectionName)
                .Query()
                .OrderByDescending(entry => entry.OccurredAtUtcTicks)
                .Limit(maximum)
                .ToEnumerable()
                .Select(ToDomain)
                .ToArray();
            return (IReadOnlyList<AuditEntry>)entries;
        }, cancellationToken);
    }

    internal Task SaveAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        entry.Validate();
        return access.RunAsync(() =>
        {
            var collection = access.GetCollection<AuditEntryDocument>(AuditCollectionName);
            collection.Upsert(FromDomain(entry));
            var obsoleteIds = collection.Query()
                .OrderByDescending(item => item.OccurredAtUtcTicks)
                .Skip(500)
                .ToEnumerable()
                .Select(item => item.Id)
                .ToArray();
            foreach (var obsoleteId in obsoleteIds)
            {
                collection.Delete(obsoleteId);
            }
        }, cancellationToken);
    }

    private static AuditEntry ToDomain(AuditEntryDocument entry) =>
        new(entry.Id, new DateTimeOffset(new DateTime(entry.OccurredAtUtcTicks, DateTimeKind.Utc)), entry.Action, entry.ProfileId, entry.Database, entry.Collection, entry.Summary);

    private static AuditEntryDocument FromDomain(AuditEntry entry) =>
        new()
        {
            Id = entry.Id,
            OccurredAtUtcTicks = entry.OccurredAt.UtcDateTime.Ticks,
            Action = entry.Action,
            ProfileId = entry.ProfileId,
            Database = entry.Database,
            Collection = entry.Collection,
            Summary = entry.Summary
        };
}
