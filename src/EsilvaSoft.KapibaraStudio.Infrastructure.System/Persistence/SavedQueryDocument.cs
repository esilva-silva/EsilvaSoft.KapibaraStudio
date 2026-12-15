using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class SavedQueryDocument
{
    [BsonId]
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public Guid? ProfileId { get; init; }

    public string Database { get; init; } = string.Empty;

    public string Collection { get; init; } = string.Empty;

    public string FilterJson { get; init; } = "{}";

    public string? ProjectionJson { get; init; }

    public string? SortJson { get; init; }

    public string? HintJson { get; init; }

    public int Limit { get; init; }

    public int Skip { get; init; }

    public int? MaxTimeMs { get; init; }

    public string? Comment { get; init; }

    public int? BatchSize { get; init; }

    public string? CollationJson { get; init; }

    public bool IsFavorite { get; init; }

    public long UpdatedAtUtcTicks { get; init; }
}
