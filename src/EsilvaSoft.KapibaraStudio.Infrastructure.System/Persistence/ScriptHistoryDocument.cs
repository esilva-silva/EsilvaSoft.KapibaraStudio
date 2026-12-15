using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed record ScriptHistoryDocument
{
    [BsonId]
    public Guid Id { get; init; }

    public string Path { get; init; } = string.Empty;

    public long LastAccessedUtcTicks { get; init; }

    public string? InputJson { get; init; }
}
