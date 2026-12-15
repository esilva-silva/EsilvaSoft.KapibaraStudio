using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>
/// Único proprietário da conexão LiteDB local (arquivo de workspace). Implementa todos os repositórios locais
/// (perfis de conexão, históricos, consultas salvas, auditoria, sessão e cofre de ambientes) como facetas do
/// mesmo arquivo físico — nunca abra uma segunda conexão ao mesmo banco. As facetas usam o mesmo <see cref="LiteDbWorkspaceAccess"/>
/// e compartilham a conexão e o cadeado do proprietário.
/// </summary>
public sealed class LiteDbConnectionProfileRepository :
    IConnectionProfileRepository,
    IConnectionProfileCredentialStatusProvider,
    IQueryHistoryRepository,
    IScriptHistoryRepository,
    ISavedQueryRepository,
    IAuditRepository,
    IWorkspaceSessionRepository,
    IEnvironmentVaultRepository,
    ILegacyCredentialInventoryRepository,
    IConsoleHistoryRepository,
    IAgentAuthorizationPolicyRepository,
    IAgentAuditRepository,
    IAgentSchemaSamplingConsentProvider,
    IAgentSchemaSamplingConsentRepository,
    IProfilerCaptureRepository,
    IImportCheckpointRepository,
    IAgentConversationRepository,
    IAgentPrincipalAuthority,
    IAgentProviderPermissionsRepository,
    ILearnedSchemaRepository,
    IDisposable
{
    private readonly LiteDatabase _database;
    private readonly LiteDbEnvironmentVault _environmentVault;
    private readonly LiteDbAgentAuthorization _agentAuthorization;
    private readonly LiteDbAgentSchemaSamplingConsent _agentSchemaSamplingConsent;
    private readonly LiteDbSchemaLearning _schemaLearning;
    private readonly LiteDbCredentialMigration _credentialMigration;
    private readonly LiteDbProfileCredentialWrite _profileCredentialWrite;
    private readonly LiteDbAgentPrincipals _agentPrincipals;
    private readonly LiteDbConnectionProfiles _connectionProfiles;
    private readonly LiteDbCredentialInventory _credentialInventory;
    private readonly LiteDbAgentConversations _agentConversations;
    private readonly LiteDbAgentProviderPermissions _agentProviderPermissions;
    private readonly LiteDbAgentAudit _agentAudit;
    private readonly LiteDbAudit _audit;
    private readonly LiteDbConsoleHistory _consoleHistory;
    private readonly LiteDbImportCheckpoint _importCheckpoint;
    private readonly LiteDbProfilerCapture _profilerCapture;
    private readonly LiteDbQueryHistory _queryHistory;
    private readonly LiteDbSavedQueries _savedQueries;
    private readonly LiteDbScriptHistory _scriptHistory;
    private readonly LiteDbSecretScan _secretScan;
    private readonly LiteDbWorkspaceSession _workspaceSession;
    private readonly object _gate = new();
    private bool _disposed;

    internal static readonly Guid InternalAgentChannelId = LiteDbAgentPrincipals.InternalAgentChannelId;
    internal const string LearnedSchemaCollectionName = LiteDbSchemaLearning.LearnedSchemaCollectionName;
    internal const int LearnedSchemaDocumentVersion = LiteDbSchemaLearning.LearnedSchemaDocumentVersion;
    internal const int RecentBatchIdCapacity = LiteDbSchemaLearning.RecentBatchIdCapacity;
    internal static readonly string[] NamespaceFieldNames = LiteDbSchemaLearning.NamespaceFieldNames;
    internal static readonly string[] FieldEntryFieldNames = LiteDbSchemaLearning.FieldEntryFieldNames;

    internal Task StartupCredentialRecovery => _profileCredentialWrite.StartupCredentialRecovery;

    public LiteDbConnectionProfileRepository(string databasePath, ISecretStore? profileSecrets = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        var directory = Path.GetDirectoryName(databasePath);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _database = new LiteDatabase($"Filename={databasePath};Connection=direct");
        try
        {
            var access = new LiteDbWorkspaceAccess(_database, _gate, ThrowIfDisposed);
            _environmentVault = new LiteDbEnvironmentVault(access);
            _agentAuthorization = new LiteDbAgentAuthorization(access);
            _agentSchemaSamplingConsent = new LiteDbAgentSchemaSamplingConsent(access);
            _schemaLearning = new LiteDbSchemaLearning(access);
            _credentialMigration = new LiteDbCredentialMigration(access);
            _profileCredentialWrite = new LiteDbProfileCredentialWrite(access, profileSecrets);
            _agentPrincipals = new LiteDbAgentPrincipals(
                access,
                profileSecrets,
                _agentAuthorization,
                _profileCredentialWrite);
            _connectionProfiles = new LiteDbConnectionProfiles(
                access,
                profileSecrets,
                _profileCredentialWrite,
                _credentialMigration,
                _schemaLearning,
                _agentSchemaSamplingConsent);
            _credentialInventory = new LiteDbCredentialInventory(access, _environmentVault);
            var agentPersistence = new LiteDbAgentPersistence(access);
            _agentConversations = new LiteDbAgentConversations(access, agentPersistence);
            _agentProviderPermissions = new LiteDbAgentProviderPermissions(access, agentPersistence);
            _agentAudit = new LiteDbAgentAudit(access);
            _audit = new LiteDbAudit(access);
            _consoleHistory = new LiteDbConsoleHistory(access);
            _importCheckpoint = new LiteDbImportCheckpoint(access);
            _profilerCapture = new LiteDbProfilerCapture(access);
            _queryHistory = new LiteDbQueryHistory(access);
            _savedQueries = new LiteDbSavedQueries(access);
            _scriptHistory = new LiteDbScriptHistory(access);
            _secretScan = new LiteDbSecretScan(access);
            _workspaceSession = new LiteDbWorkspaceSession(access);

            lock (_gate)
            {
                var collection = _database.GetCollection<ConnectionProfileDocument>(LiteDbConnectionProfiles.CollectionName);
                collection.EnsureIndex(profile => profile.Name, unique: true);
                _database.GetCollection<QueryHistoryDocument>(LiteDbQueryHistory.QueryHistoryCollectionName)
                    .EnsureIndex(entry => entry.ExecutedAtUtc);
                _database.GetCollection<ScriptHistoryDocument>(LiteDbScriptHistory.ScriptHistoryCollectionName)
                    .EnsureIndex(entry => entry.LastAccessedUtcTicks);
                _database.GetCollection<SavedQueryDocument>(LiteDbSavedQueries.SavedQueriesCollectionName)
                    .EnsureIndex(entry => entry.UpdatedAtUtcTicks);
                _database.GetCollection<AuditEntryDocument>(LiteDbAudit.AuditCollectionName)
                    .EnsureIndex(entry => entry.OccurredAtUtcTicks);
            }
        }
        catch
        {
            // A failed constructor never hands the owner to DI. Release the file before propagating the error.
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _database.Dispose();
            _disposed = true;
        }
    }

    public EnvironmentVault LoadEnvironments() =>
        _environmentVault.LoadEnvironments();

    public void SaveEnvironments(EnvironmentVault vault) =>
        _environmentVault.SaveEnvironments(vault);

    Task<AgentAuthorizationPolicySnapshot?> IAgentAuthorizationPolicyProvider.LoadAsync(
        Guid principalId, CancellationToken cancellationToken) =>
        _agentAuthorization.LoadAsync(principalId, cancellationToken);

    Task<AgentAuthorizationPolicySnapshot> IAgentAuthorizationPolicyRepository.SaveAsync(
        Guid principalId,
        IReadOnlyList<AgentPermissionGrant> grants,
        long expectedRevision,
        CancellationToken cancellationToken) =>
        _agentAuthorization.SaveAsync(principalId, grants, expectedRevision, cancellationToken);

    Task<bool> IAgentSchemaSamplingConsentProvider.HasLocalConsentAsync(
        AgentSchemaSamplingRequest request, CancellationToken cancellationToken) =>
        _agentSchemaSamplingConsent.HasLocalConsentAsync(request, cancellationToken);

    Task<AgentSchemaSamplingConsentSnapshot?> IAgentSchemaSamplingConsentRepository.LoadAsync(
        Guid principalId, CancellationToken cancellationToken) =>
        _agentSchemaSamplingConsent.LoadAsync(principalId, cancellationToken);

    Task<AgentSchemaSamplingConsentSnapshot> IAgentSchemaSamplingConsentRepository.SaveAsync(
        Guid principalId,
        IReadOnlyList<AgentSchemaSamplingConsentGrant> consents,
        long expectedRevision,
        CancellationToken cancellationToken) =>
        _agentSchemaSamplingConsent.SaveAsync(principalId, consents, expectedRevision, cancellationToken);

    public Task<LearnedSchemaSnapshot?> GetAsync(LearnedSchemaKey key, CancellationToken cancellationToken) =>
        _schemaLearning.GetAsync(key, cancellationToken);

    public Task<LearnedSchemaReadResult> ReadLearnedSchemaAsync(LearnedSchemaKey key, CancellationToken cancellationToken) =>
        _schemaLearning.ReadLearnedSchemaAsync(key, cancellationToken);

    public Task<IReadOnlyList<LearnedSchemaKey>> ListKeysAsync(Guid profileId, CancellationToken cancellationToken) =>
        _schemaLearning.ListKeysAsync(profileId, cancellationToken);

    public Task<bool> WasBatchCommittedAsync(LearnedSchemaKey key, Guid batchId, CancellationToken cancellationToken) =>
        _schemaLearning.WasBatchCommittedAsync(key, batchId, cancellationToken);

    public Task<SchemaCommitResult> ApplyAsync(SchemaObservationDelta delta, CancellationToken cancellationToken) =>
        _schemaLearning.ApplyAsync(delta, cancellationToken);

    public Task RenameAsync(LearnedSchemaKey source, LearnedSchemaKey destination, CancellationToken cancellationToken) =>
        _schemaLearning.RenameAsync(source, destination, cancellationToken);

    public Task<int> RemoveAsync(LearnedSchemaKey key, CancellationToken cancellationToken) =>
        _schemaLearning.RemoveAsync(key, cancellationToken);

    public Task<int> RemoveDatabaseAsync(Guid profileId, string database, CancellationToken cancellationToken) =>
        _schemaLearning.RemoveDatabaseAsync(profileId, database, cancellationToken);

    public Task<int> RemoveProfileAsync(Guid profileId, CancellationToken cancellationToken) =>
        _schemaLearning.RemoveProfileAsync(profileId, cancellationToken);

    public Task<LearnedSchemaHydrationResult> ReadAvailabilityAsync(LearnedSchemaKey key, CancellationToken cancellationToken) =>
        _schemaLearning.ReadAvailabilityAsync(key, cancellationToken);

    internal Task<CredentialMigrationPreparation> PrepareCredentialMigrationAsync(Guid profileId,
        CancellationToken cancellationToken) =>
        _credentialMigration.PrepareCredentialMigrationAsync(profileId, cancellationToken);

    internal Task<bool> BeginCredentialMigrationWriteAsync(CredentialMigrationPreparation candidate,
        CancellationToken cancellationToken) =>
        _credentialMigration.BeginCredentialMigrationWriteAsync(candidate, cancellationToken);

    internal Task ReleaseCredentialMigrationWriteAsync(SecretReference reference) =>
        _credentialMigration.ReleaseCredentialMigrationWriteAsync(reference);

    internal Task<bool> CommitCredentialMigrationAsync(CredentialMigrationPreparation candidate,
        CancellationToken cancellationToken) =>
        _credentialMigration.CommitCredentialMigrationAsync(candidate, cancellationToken);

    internal Task<Guid?> BeginOrphanedCredentialCleanupAsync(Guid profileId, SecretReference reference,
        CancellationToken cancellationToken) =>
        _credentialMigration.BeginOrphanedCredentialCleanupAsync(profileId, reference, cancellationToken);

    internal Task<bool> CompleteOrphanedCredentialCleanupAsync(Guid profileId, SecretReference reference,
        Guid claimId) =>
        _credentialMigration.CompleteOrphanedCredentialCleanupAsync(profileId, reference, claimId);

    internal Task ReleaseOrphanedCredentialCleanupAsync(SecretReference reference) =>
        _credentialMigration.ReleaseOrphanedCredentialCleanupAsync(reference);

    internal static string? RedactInlinePassword(string uri) =>
        LiteDbCredentialMigration.RedactInlinePassword(uri);

    internal Task<CredentialRecoverySnapshot> GetPendingCredentialRecoveryAsync(CancellationToken cancellationToken) =>
        _profileCredentialWrite.GetPendingCredentialRecoveryAsync(cancellationToken);

    public Task<int> CountPendingCredentialRecoveryAsync(CancellationToken cancellationToken = default) =>
        _profileCredentialWrite.CountPendingCredentialRecoveryAsync(cancellationToken);

    internal void StartCredentialRecovery(ILegacyConnectionCredentialMigration migration) =>
        _profileCredentialWrite.StartCredentialRecovery(migration, () => _agentPrincipals.RecoverPendingChannelsAsync());

    internal void MarkCredentialRecoveryPassCompleted() =>
        _profileCredentialWrite.MarkCredentialRecoveryPassCompleted();

    public Task<bool> HasPendingCredentialCleanupAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        _profileCredentialWrite.HasPendingCredentialCleanupAsync(profileId, cancellationToken);

    public Task<bool> RecoverPendingProfileCredentialWriteAsync(Guid profileId,
        CancellationToken cancellationToken = default) =>
        _profileCredentialWrite.RecoverPendingProfileCredentialWriteAsync(profileId, cancellationToken);

    public Task<bool> RecoverPendingProfileCredentialCleanupAsync(SecretReference reference,
        CancellationToken cancellationToken = default) =>
        _profileCredentialWrite.RecoverPendingProfileCredentialCleanupAsync(reference, cancellationToken);

    public Task<AgentPrincipalIssueResult> IssueInternalAsync(CancellationToken cancellationToken = default) =>
        _agentPrincipals.IssueInternalAsync(cancellationToken);

    public Task<Guid> GetInternalPrincipalIdAsync(CancellationToken cancellationToken = default) =>
        _agentPrincipals.GetInternalPrincipalIdAsync(cancellationToken);

    public Task<AgentChannelEnrollmentResult> EnrollExternalChannelAsync(CancellationToken cancellationToken = default) =>
        _agentPrincipals.EnrollExternalChannelAsync(cancellationToken);

    public Task<AgentChannelEnrollmentResult> EnrollSessionChannelAsync(CancellationToken cancellationToken = default) =>
        _agentPrincipals.EnrollSessionChannelAsync(cancellationToken);

    public Task<int> RevokeOrphanSessionChannelsAsync(IReadOnlyCollection<Guid> activeChannelIds,
        CancellationToken cancellationToken = default) =>
        _agentPrincipals.RevokeOrphanSessionChannelsAsync(activeChannelIds, cancellationToken);

    public Task<AgentPrincipalIssueResult> AuthenticateExternalAsync(Guid channelId, string proof,
        CancellationToken cancellationToken = default) =>
        _agentPrincipals.AuthenticateExternalAsync(channelId, proof, cancellationToken);

    public Task<bool> IsCurrentAsync(AgentPrincipal principal, CancellationToken cancellationToken = default) =>
        _agentPrincipals.IsCurrentAsync(principal, cancellationToken);

    public Task<AgentChannelRevocationStatus> RevokeExternalChannelAsync(Guid channelId,
        CancellationToken cancellationToken = default) =>
        _agentPrincipals.RevokeExternalChannelAsync(channelId, cancellationToken);

    public Task<int> RecoverPendingChannelsAsync(CancellationToken cancellationToken = default) =>
        _agentPrincipals.RecoverPendingChannelsAsync(cancellationToken);

    public Task<IReadOnlyList<ConnectionProfile>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _connectionProfiles.GetAllAsync(cancellationToken);

    public Task SaveAsync(ConnectionProfile profile, CancellationToken cancellationToken = default) =>
        _connectionProfiles.SaveAsync(profile, cancellationToken);

    public Task DeleteAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        _connectionProfiles.DeleteAsync(profileId, cancellationToken);

    public Task<LegacyCredentialInventory> ReadAsync(CancellationToken cancellationToken = default) =>
        _credentialInventory.ReadAsync(cancellationToken);

    Task<AgentPersistenceResult<IReadOnlyList<AgentConversationSummary>>> IAgentConversationRepository.ListAsync(
        string? providerId, CancellationToken cancellationToken) =>
        _agentConversations.ListAsync(providerId, cancellationToken);

    Task<AgentPersistenceResult<AgentConversation>> IAgentConversationRepository.GetAsync(
        Guid conversationId, CancellationToken cancellationToken) =>
        _agentConversations.GetAsync(conversationId, cancellationToken);

    Task<AgentPersistenceResult<AgentConversation>> IAgentConversationRepository.SaveAsync(
        AgentConversation conversation, long expectedRevision, CancellationToken cancellationToken) =>
        _agentConversations.SaveAsync(conversation, expectedRevision, cancellationToken);

    Task<AgentPersistenceOutcome> IAgentConversationRepository.DeleteAsync(
        Guid conversationId, long? expectedRevision, CancellationToken cancellationToken) =>
        _agentConversations.DeleteAsync(conversationId, expectedRevision, cancellationToken);

    Task<AgentPersistenceResult<int>> IAgentConversationRepository.DeleteAllAsync(
        string? providerId, CancellationToken cancellationToken) =>
        _agentConversations.DeleteAllAsync(providerId, cancellationToken);

    Task<AgentPersistenceResult<int>> IAgentConversationRepository.PruneExpiredReasoningAsync(
        DateTimeOffset nowUtc, int maximumRetentionDays, CancellationToken cancellationToken) =>
        _agentConversations.PruneExpiredReasoningAsync(nowUtc, maximumRetentionDays, cancellationToken);

    Task<AgentPersistenceResult<int>> IAgentConversationRepository.PurgeReasoningAsync(
        string providerId, CancellationToken cancellationToken) =>
        _agentConversations.PurgeReasoningAsync(providerId, cancellationToken);

    Task<AgentPersistenceOutcome> IAgentConversationRepository.SetReasoningRetentionPolicyAsync(
        bool enabled, int retentionDays, CancellationToken cancellationToken) =>
        _agentConversations.SetReasoningRetentionPolicyAsync(enabled, retentionDays, cancellationToken);

    Task<AgentPersistenceResult<AgentProviderPermissions>> IAgentProviderPermissionsRepository.LoadAsync(
        string providerId, CancellationToken cancellationToken) =>
        _agentProviderPermissions.LoadAsync(providerId, cancellationToken);

    Task<AgentPersistenceResult<AgentProviderPermissions>> IAgentProviderPermissionsRepository.SaveAsync(
        AgentProviderPermissions permissions, long expectedRevision, CancellationToken cancellationToken) =>
        _agentProviderPermissions.SaveAsync(permissions, expectedRevision, cancellationToken);

    Task IAgentAuditRepository.AppendAsync(AgentAuditEvent entry, CancellationToken cancellationToken) =>
        _agentAudit.AppendAsync(entry, cancellationToken);

    Task<IReadOnlyList<AgentAuditEvent>> IAgentAuditRepository.GetRecentAsync(int maximum, CancellationToken cancellationToken) =>
        _agentAudit.GetRecentAsync(maximum, cancellationToken);

    Task<IReadOnlyList<AgentAuditEvent>> IAgentAuditRepository.GetPendingAsync(int maximum, CancellationToken cancellationToken) =>
        _agentAudit.GetPendingAsync(maximum, cancellationToken);

    public Task<IReadOnlyList<AuditEntry>> GetRecentAuditAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        _audit.GetRecentAuditAsync(maximum, cancellationToken);

    public Task SaveAsync(AuditEntry entry, CancellationToken cancellationToken = default) =>
        _audit.SaveAsync(entry, cancellationToken);

    public Task SaveConsoleHistoryAsync(ConsoleHistoryEntry entry, CancellationToken cancellationToken = default) =>
        _consoleHistory.SaveConsoleHistoryAsync(entry, cancellationToken);

    public Task<IReadOnlyList<ConsoleHistoryEntry>> GetConsoleHistoryAsync(int maximum = 100, CancellationToken cancellationToken = default) =>
        _consoleHistory.GetConsoleHistoryAsync(maximum, cancellationToken);

    Task<IReadOnlyList<ImportCheckpoint>> IImportCheckpointRepository.GetPendingAsync(CancellationToken cancellationToken) =>
        _importCheckpoint.GetPendingAsync(cancellationToken);

    Task IImportCheckpointRepository.CreateAsync(ImportCheckpoint checkpoint, CancellationToken cancellationToken) =>
        _importCheckpoint.CreateAsync(checkpoint, cancellationToken);

    Task IImportCheckpointRepository.UpdateAsync(ImportCheckpoint checkpoint, CancellationToken cancellationToken) =>
        _importCheckpoint.UpdateAsync(checkpoint, cancellationToken);

    Task IImportCheckpointRepository.ResetForRestartAsync(ImportCheckpoint expected, ImportCheckpoint restarted,
        CancellationToken cancellationToken) =>
        _importCheckpoint.ResetForRestartAsync(expected, restarted, cancellationToken);

    Task IImportCheckpointRepository.CompleteAsync(Guid id, CancellationToken cancellationToken) =>
        _importCheckpoint.CompleteAsync(id, cancellationToken);

    public Task<IReadOnlyList<ProfilerCaptureTicket>> GetPendingAsync(CancellationToken cancellationToken = default) =>
        _profilerCapture.GetPendingAsync(cancellationToken);

    public Task CreateAsync(ProfilerCaptureTicket ticket, CancellationToken cancellationToken = default) =>
        _profilerCapture.CreateAsync(ticket, cancellationToken);

    public Task UpdateAsync(ProfilerCaptureTicket ticket, CancellationToken cancellationToken = default) =>
        _profilerCapture.UpdateAsync(ticket, cancellationToken);

    public Task CompleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _profilerCapture.CompleteAsync(id, cancellationToken);

    public Task<IReadOnlyList<QueryHistoryEntry>> GetRecentAsync(Guid? profileId, int maximum = QueryHistoryReadPolicy.DefaultMaximum, CancellationToken cancellationToken = default) =>
        _queryHistory.GetRecentAsync(profileId, maximum, cancellationToken);

    public Task SaveAsync(QueryHistoryEntry entry, CancellationToken cancellationToken = default) =>
        _queryHistory.SaveAsync(entry, cancellationToken);

    public Task<IReadOnlyList<SavedQuery>> GetAllAsync(Guid? profileId, CancellationToken cancellationToken = default) =>
        _savedQueries.GetAllAsync(profileId, cancellationToken);

    public Task SaveAsync(SavedQuery query, CancellationToken cancellationToken = default) =>
        _savedQueries.SaveAsync(query, cancellationToken);

    public Task DeleteSavedAsync(Guid id, CancellationToken cancellationToken = default) =>
        _savedQueries.DeleteSavedAsync(id, cancellationToken);

    public Task<IReadOnlyList<ScriptHistoryEntry>> GetRecentAsync(int maximum = 50, CancellationToken cancellationToken = default) =>
        _scriptHistory.GetRecentAsync(maximum, cancellationToken);

    public Task SaveAsync(ScriptHistoryEntry entry, CancellationToken cancellationToken = default) =>
        _scriptHistory.SaveAsync(entry, cancellationToken);

    internal Task<IReadOnlyList<string>> FindCollectionsContainingAsync(IReadOnlyCollection<string> canaries,
        CancellationToken cancellationToken = default) =>
        _secretScan.FindCollectionsContainingAsync(canaries, cancellationToken);

    public Task<WorkspaceSession> LoadSessionAsync(CancellationToken cancellationToken = default) =>
        _workspaceSession.LoadSessionAsync(cancellationToken);

    public Task SaveSessionAsync(WorkspaceSession session, CancellationToken cancellationToken = default) =>
        _workspaceSession.SaveSessionAsync(session, cancellationToken);

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
