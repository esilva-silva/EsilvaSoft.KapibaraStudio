using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class CredentialMigrationDocument
{
    [BsonId]
    public Guid ProfileId { get; init; }
    public Guid SecretReferenceId { get; init; }
    public int SecretReferenceVersion { get; init; }
    public Guid? SourceGenerationId { get; init; }
    public Guid? CleanupClaimId { get; init; }
    /// <summary>Additive: documents written before this field existed deserialize with version 1.</summary>
    public int SchemaVersion { get; init; } = LiteDbCredentialJournal.CredentialJournalSchemaVersion;
}
