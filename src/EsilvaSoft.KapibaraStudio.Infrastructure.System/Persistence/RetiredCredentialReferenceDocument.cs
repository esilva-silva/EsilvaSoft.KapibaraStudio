using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class RetiredCredentialReferenceDocument
{
    [BsonId]
    public Guid Id { get; init; }
    public int Version { get; init; }
}
