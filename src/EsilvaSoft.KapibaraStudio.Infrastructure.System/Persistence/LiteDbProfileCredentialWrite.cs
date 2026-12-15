using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class LiteDbProfileCredentialWrite(
    LiteDbWorkspaceAccess access,
    ISecretStore? profileSecrets)
{
    internal const string ProfileCredentialWriteCollectionName = "profileCredentialWrites";
    internal const string ProfileCredentialCleanupCollectionName = "profileCredentialCleanup";
    private const string RetiredProfileCredentialCollectionName = "retiredProfileCredentials";
    private readonly HashSet<Guid> _activeProfileCredentialWrites = [];

    /// <summary>Secret-free snapshot of every durable credential recovery record, taken under the owner gate.</summary>
    internal Task<CredentialRecoverySnapshot> GetPendingCredentialRecoveryAsync(CancellationToken cancellationToken) =>
        access.RunAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var migrations = access.GetCollection<CredentialMigrationDocument>(LiteDbCredentialMigration.CredentialMigrationCollectionName)
                .FindAll().ToArray();
            var writes = access.GetCollection<ProfileCredentialWriteDocument>(ProfileCredentialWriteCollectionName)
                .FindAll().ToArray();
            var cleanups = access.GetCollection<ProfileCredentialCleanupDocument>(ProfileCredentialCleanupCollectionName)
                .FindAll().ToArray();
            foreach (var version in migrations.Select(item => item.SchemaVersion)
                         .Concat(writes.Select(item => item.SchemaVersion))
                         .Concat(cleanups.Select(item => item.SchemaVersion)))
                LiteDbCredentialJournal.EnsureKnownCredentialJournal(version);
            return new CredentialRecoverySnapshot(
                migrations.Select(item => item.ProfileId).ToArray(),
                writes.Select(item => item.ProfileId).ToArray(),
                cleanups.Select(item => new SecretReference(item.Id, item.Version)).ToArray());
        }, cancellationToken);

    /// <summary>
    /// Count only; no profile, URI or reference leaves the owner for status display. If the last automatic
    /// recovery pass stopped on an unexpected error while work remains, the error is reported instead of a
    /// count, with a fixed message, so the failure stays visible rather than looking like ordinary backlog.
    /// </summary>
    internal async Task<int> CountPendingCredentialRecoveryAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = await GetPendingCredentialRecoveryAsync(cancellationToken).ConfigureAwait(false);
        if (snapshot.Count > 0 && Volatile.Read(ref _credentialRecoveryFailed))
            throw new InvalidOperationException(
                "A recuperação automática de credenciais falhou; os registros foram preservados para nova tentativa.");
        return snapshot.Count;
    }

    private bool _credentialRecoveryFailed;

    /// <summary>Completion of the startup pass; exposed for tests and orderly shutdown only.</summary>
    internal Task StartupCredentialRecovery { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Starts one background pass over durable credential journals and channel enrollments when the owner is
    /// composed. It never blocks the caller, uses this owner (no second LiteDB connection) and leaves every
    /// record in place on failure. Typed OS-store failures simply remain counted; any other error sets a flag
    /// reported by <see cref="CountPendingCredentialRecoveryAsync"/>.
    /// </summary>
    internal void StartCredentialRecovery(ILegacyConnectionCredentialMigration migration, Func<Task<int>> recoverChannels)
    {
        ArgumentNullException.ThrowIfNull(migration);
        StartupCredentialRecovery = Task.Run(async () =>
        {
            try
            {
                await migration.ResumePendingAsync().ConfigureAwait(false);
                await recoverChannels().ConfigureAwait(false);
            }
            catch (ObjectDisposedException) { /* Application closed during startup; journals stay durable. */ }
            catch (Exception) { Volatile.Write(ref _credentialRecoveryFailed, true); }
        });
    }

    internal void MarkCredentialRecoveryPassCompleted() => Volatile.Write(ref _credentialRecoveryFailed, false);

    internal Task ReserveProfileCredentialWriteAsync(Guid profileId, SecretReference reference,
        CancellationToken cancellationToken) => access.RunAsync(() =>
    {
        var journal = access.GetCollection<ProfileCredentialWriteDocument>(ProfileCredentialWriteCollectionName);
        if (journal.FindById(profileId) is not null)
            throw new InvalidOperationException("Há uma gravação de credencial pendente. Recupere-a antes de salvar a conexão.");
        journal.Insert(new ProfileCredentialWriteDocument
        {
            ProfileId = profileId, SecretReferenceId = reference.Id, SecretReferenceVersion = reference.Version
        });
        _activeProfileCredentialWrites.Add(reference.Id);
    }, cancellationToken);

    internal Task<bool> ReleaseProfileCredentialWriteAsync(SecretReference reference) => access.RunAsync(() =>
        _activeProfileCredentialWrites.Remove(reference.Id), CancellationToken.None);

    internal bool IsUnavailableProfileCredentialReference(SecretReference reference) =>
        access.GetCollection<RetiredProfileCredentialDocument>(RetiredProfileCredentialCollectionName)
            .FindById(reference.Id) is not null ||
        access.GetCollection<ProfileCredentialWriteDocument>(ProfileCredentialWriteCollectionName)
            .FindAll().Any(write => write.SecretReferenceId == reference.Id) ||
        access.GetCollection<ProfileCredentialCleanupDocument>(ProfileCredentialCleanupCollectionName)
            .FindById(reference.Id) is not null;

    internal Task<bool> HasPendingCredentialCleanupAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        access.RunAsync(() => access.GetCollection<ProfileCredentialCleanupDocument>(ProfileCredentialCleanupCollectionName)
            .FindAll().Any(cleanup => cleanup.ProfileId == profileId), cancellationToken);

    /// <summary>
    /// Explicit recovery after a failed save or restart. The journal excludes the URI and survives a crash
    /// after the OS-store write. A retired marker prevents later resurrection of a deleted shared reference.
    /// </summary>
    internal async Task<bool> RecoverPendingProfileCredentialWriteAsync(Guid profileId,
        CancellationToken cancellationToken = default)
    {
        var pending = await access.RunAsync(() =>
        {
            var write = access.GetCollection<ProfileCredentialWriteDocument>(ProfileCredentialWriteCollectionName)
                .FindById(profileId);
            if (write is null || _activeProfileCredentialWrites.Contains(write.SecretReferenceId)) return null;
            LiteDbCredentialJournal.EnsureKnownCredentialJournal(write.SchemaVersion);
            if (access.GetCollection<ConnectionProfileDocument>(LiteDbConnectionProfiles.CollectionName).FindAll()
                .Any(profile => profile.SecretReferenceId == write.SecretReferenceId)) return null;
            return new SecretReference(write.SecretReferenceId, write.SecretReferenceVersion);
        }, cancellationToken).ConfigureAwait(false);
        if (pending is null || profileSecrets is null) return false;
        var removed = await DeleteProfileSecretAsync(pending, cancellationToken).ConfigureAwait(false);
        if (!removed) return false;
        return await access.RunAsync(() =>
        {
            var journal = access.GetCollection<ProfileCredentialWriteDocument>(ProfileCredentialWriteCollectionName);
            var current = journal.FindById(profileId);
            if (current is null || current.SecretReferenceId != pending.Id ||
                current.SecretReferenceVersion != pending.Version ||
                access.GetCollection<ConnectionProfileDocument>(LiteDbConnectionProfiles.CollectionName).FindAll()
                    .Any(profile => profile.SecretReferenceId == pending.Id)) return false;
            access.InTransaction(() =>
            {
                access.GetCollection<RetiredProfileCredentialDocument>(RetiredProfileCredentialCollectionName)
                    .Upsert(new RetiredProfileCredentialDocument { Id = pending.Id, Version = pending.Version });
                journal.Delete(profileId);
            });
            return true;
        }, CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>Removes a replaced secret only after the last profile reference was committed away.</summary>
    internal async Task<bool> RecoverPendingProfileCredentialCleanupAsync(SecretReference reference,
        CancellationToken cancellationToken = default)
    {
        var eligible = await access.RunAsync(() =>
        {
            var pending = access.GetCollection<ProfileCredentialCleanupDocument>(ProfileCredentialCleanupCollectionName)
                .FindById(reference.Id);
            if (pending is null || pending.Version != reference.Version) return false;
            LiteDbCredentialJournal.EnsureKnownCredentialJournal(pending.SchemaVersion);
            return !access.GetCollection<ConnectionProfileDocument>(LiteDbConnectionProfiles.CollectionName).FindAll()
                .Any(profile => profile.SecretReferenceId == reference.Id);
        }, cancellationToken).ConfigureAwait(false);
        if (!eligible || profileSecrets is null) return false;
        if (!await DeleteProfileSecretAsync(reference, cancellationToken).ConfigureAwait(false)) return false;
        return await access.RunAsync(() =>
        {
            var journal = access.GetCollection<ProfileCredentialCleanupDocument>(ProfileCredentialCleanupCollectionName);
            var pending = journal.FindById(reference.Id);
            if (pending is null || pending.Version != reference.Version ||
                access.GetCollection<ConnectionProfileDocument>(LiteDbConnectionProfiles.CollectionName).FindAll()
                    .Any(profile => profile.SecretReferenceId == reference.Id)) return false;
            access.InTransaction(() =>
            {
                access.GetCollection<RetiredProfileCredentialDocument>(RetiredProfileCredentialCollectionName)
                    .Upsert(new RetiredProfileCredentialDocument { Id = reference.Id, Version = reference.Version });
                journal.Delete(reference.Id);
            });
            return true;
        }, CancellationToken.None).ConfigureAwait(false);
    }

    internal async Task<bool> DeleteProfileSecretAsync(SecretReference reference, CancellationToken cancellationToken)
    {
        try
        {
            var result = await profileSecrets!.DeleteAsync(reference, cancellationToken).ConfigureAwait(false);
            return result.IsSuccess || result.Failure?.Code == Application.SecretStoreFailureCode.NotFound;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A retry can reach the store before staging its new reference. Discard store diagnostics here too.
            throw new OperationCanceledException(cancellationToken);
        }
        catch (Exception) { return false; }
    }
}
