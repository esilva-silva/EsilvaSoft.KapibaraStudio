namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>A secret-free outcome. FailureCode is set only for a typed store failure.</summary>
public sealed record LegacyConnectionCredentialMigrationResult(
    LegacyConnectionCredentialMigrationStatus Status,
    SecretStoreFailureCode? FailureCode = null);
