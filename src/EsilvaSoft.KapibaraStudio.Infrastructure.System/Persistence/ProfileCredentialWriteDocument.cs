using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class ProfileCredentialWriteDocument
{
    [BsonId] public Guid ProfileId { get; init; }
    public Guid SecretReferenceId { get; init; }
    public int SecretReferenceVersion { get; init; }
    public int SchemaVersion { get; init; } = LiteDbCredentialJournal.CredentialJournalSchemaVersion;
}
