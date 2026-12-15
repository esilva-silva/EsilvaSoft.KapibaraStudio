using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Identifies the validated input and destination without retaining the profile or the raw path.</summary>
internal sealed class StandaloneImportBinding(ConnectionProfile profile, StandaloneImportRequest request, string path, string digest)
{
    private readonly Guid _profileId = profile.Id;
    private readonly Guid? _generation = profile.SourceGenerationId;
    private readonly string _database = request.TargetDatabase;
    private readonly string _collection = request.TargetCollection;
    private readonly string _pathHash = ImportCheckpointRecovery.Sha256OfText(path);
    private readonly string _planHash = StandalonePlanHash(request);
    private readonly Guid? _restartId = request.RestartCheckpointId;

    internal ImportRestartDecision Evaluate(ImportCheckpoint checkpoint, bool targetIsEmpty) =>
        ImportCheckpointRecovery.EvaluateBound(checkpoint, ImportCheckpointKind.StandaloneFile,
            _database, _collection, _profileId, _generation, _pathHash, digest, _planHash, targetIsEmpty);

    internal async Task<ImportCheckpoint> PrepareForEmptyTargetAsync(IImportCheckpointRepository checkpoints,
        long total, CancellationToken cancellationToken)
    {
        if (_restartId is not { } restartId)
        {
            var checkpoint = new ImportCheckpoint(ImportCheckpoint.CurrentVersion, Guid.NewGuid(),
                ImportCheckpointKind.StandaloneFile, _profileId, _generation,
                _pathHash, digest, _planHash, _database, _collection,
                0, total, 0, 0, 0, ImportCheckpointState.Prepared, DateTimeOffset.UtcNow);
            await checkpoints.CreateAsync(checkpoint, cancellationToken).ConfigureAwait(false);
            return checkpoint;
        }

        var pending = await checkpoints.GetPendingAsync(cancellationToken).ConfigureAwait(false);
        var existing = pending.SingleOrDefault(item => item.Id == restartId)
            ?? throw new InvalidOperationException("Checkpoint de importação não encontrado; verifique novamente.");
        if (!Evaluate(existing, targetIsEmpty: true).CanRestartFromBeginning)
            throw new InvalidOperationException("O checkpoint não corresponde à fonte, ao plano ou ao destino atual; verifique novamente.");

        var restarted = existing with
        {
            ProcessedDocuments = 0, InsertedDocuments = 0, ModifiedDocuments = 0, IgnoredDocuments = 0,
            State = ImportCheckpointState.Prepared,
            UpdatedAtUtc = NextCheckpointTime(existing.UpdatedAtUtc)
        };
        await checkpoints.ResetForRestartAsync(existing, restarted, cancellationToken).ConfigureAwait(false);
        return restarted;
    }

    private static string StandalonePlanHash(StandaloneImportRequest request) =>
        ImportCheckpointRecovery.Sha256OfText(JsonSerializer.Serialize(new
        {
            request.TargetDatabase, request.TargetCollection, request.Schema, request.DuplicatePolicy
        }));

    private static DateTimeOffset NextCheckpointTime(DateTimeOffset previous) =>
        DateTimeOffset.UtcNow > previous ? DateTimeOffset.UtcNow : previous.AddTicks(1);
}
