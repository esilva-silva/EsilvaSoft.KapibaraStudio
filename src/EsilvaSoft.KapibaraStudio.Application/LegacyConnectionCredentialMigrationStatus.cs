namespace EsilvaSoft.KapibaraStudio.Application;

public enum LegacyConnectionCredentialMigrationStatus
{
    Migrated,
    AlreadyMigrated,
    NotEligible,
    ProfileNotFound,
    Conflict,
    OrphanCleaned,
    SecretStoreFailed,
    VerificationFailed
}
