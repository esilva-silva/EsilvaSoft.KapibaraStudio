using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class AuditEntryDocument
{
    [BsonId]
    public Guid Id { get; init; }

    public long OccurredAtUtcTicks { get; init; }

    public string Action { get; init; } = string.Empty;

    public Guid? ProfileId { get; init; }

    public string? Database { get; init; }

    public string? Collection { get; init; }

    public string Summary { get; init; } = string.Empty;
}
