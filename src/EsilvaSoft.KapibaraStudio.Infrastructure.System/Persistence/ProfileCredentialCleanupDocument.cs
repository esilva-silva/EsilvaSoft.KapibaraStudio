using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class ProfileCredentialCleanupDocument
{
    [BsonId] public Guid Id { get; init; }
    public int Version { get; init; }
    public Guid ProfileId { get; init; }
    public int SchemaVersion { get; init; } = LiteDbCredentialJournal.CredentialJournalSchemaVersion;
}
