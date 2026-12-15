using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Durable recovery work by kind. Contains identifiers and opaque references only.</summary>
internal sealed record CredentialRecoverySnapshot(
    IReadOnlyList<Guid> MigrationProfileIds,
    IReadOnlyList<Guid> PendingWriteProfileIds,
    IReadOnlyList<SecretReference> PendingCleanups)
{
    public int Count => MigrationProfileIds.Count + PendingWriteProfileIds.Count + PendingCleanups.Count;
}
