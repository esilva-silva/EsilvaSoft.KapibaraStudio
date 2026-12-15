namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Explicit, restartable migration of one legacy MongoDB profile.</summary>
public interface ILegacyConnectionCredentialMigration
{
    Task<LegacyConnectionCredentialMigrationResult> MigrateAsync(Guid profileId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resumes every durable credential journal left by a crash or a failed OS-store call: interrupted
    /// migrations, uncommitted profile saves and replaced/deleted references awaiting removal. Never starts a
    /// migration the user did not request and never writes a plaintext fallback.
    /// </summary>
    Task<LegacyConnectionCredentialRecoveryResult> ResumePendingAsync(CancellationToken cancellationToken = default);
}
