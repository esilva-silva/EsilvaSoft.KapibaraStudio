using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using static EsilvaSoft.KapibaraStudio.Infrastructure.MongoDatabasePackageFormat;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Exporta e importa bancos inteiros como Extended JSON, com manifesto versionado por operação.</summary>
internal static class MongoDatabaseExportImportService
{
    private const int MaximumBatchDocuments = 500;
    private const int MaximumBatchBytes = 4 * 1024 * 1024;
    /// <summary>A single Extended JSON document is bounded to 32 MiB; parsed BSON is additionally capped at MongoDB's 16 MiB limit.</summary>
    private const int MaximumDocumentJsonBytes = 32 * 1024 * 1024;
    private const int MaximumBsonDocumentBytes = 16 * 1024 * 1024;
    // A million 32-byte fingerprints plus HashSet overhead is bounded to tens of MiB.
    internal const int MaximumRejectPreflightDocuments = 1_000_000;

    public static Task<DatabaseExportResult> ExportDatabaseAsync(MongoOperationContext context, IMongoDatabaseExportFileAccess files, DatabaseExportRequest request, IReadOnlyList<string> collectionNames, CancellationToken cancellationToken) =>
        MongoDatabaseExporter.ExportDatabaseAsync(context, files, request, collectionNames, cancellationToken);

    public static async Task<ImportRestartDecision> InspectRestartAsync(MongoOperationContext context,
        IMongoDatabaseExportFileAccess files, ConnectionProfile profile, DatabaseImportRequest request,
        IImportCheckpointRepository checkpoints, Guid checkpointId, CancellationToken cancellationToken)
    {
        var preflight = await PrepareImportAsync(files, request, cancellationToken).ConfigureAwait(false);
        var pending = await checkpoints.GetPendingAsync(cancellationToken).ConfigureAwait(false);
        var checkpoint = pending.SingleOrDefault(item => item.Id == checkpointId);
        if (checkpoint is null) return new(false, "checkpoint-missing");
        var targetDatabase = context.CreateClient().GetDatabase(request.TargetDatabase);
        var empty = await IsTargetEmptyAsync(targetDatabase, cancellationToken).ConfigureAwait(false);
        return ImportCheckpointRecovery.EvaluateBound(checkpoint, ImportCheckpointKind.LogicalPackage,
            request.TargetDatabase, null, profile.Id, profile.SourceGenerationId,
            ImportCheckpointRecovery.Sha256OfText(preflight.SourceDirectory),
            PackageSourceHash(preflight.Manifest, preflight.Collections), PackagePlanHash(request), empty);
    }

    public static Task<DatabaseImportPreview> PreviewDatabaseImportAsync(MongoOperationContext context,
        IMongoDatabaseExportFileAccess files, ConnectionProfile profile, DatabaseImportRequest request,
        CancellationToken cancellationToken) =>
        MongoLogicalDatabaseImportPreview.PreviewAsync(context, files, profile, request, cancellationToken);

    public static async Task<DatabaseImportResult> ImportDatabaseAsync(MongoOperationContext context,
        IMongoDatabaseExportFileAccess files, ConnectionProfile profile, DatabaseImportRequest request,
        IImportCheckpointRepository? checkpoints, CancellationToken cancellationToken)
    {
        DatabaseImportProgress? lastValidation = null;
        PreparedImport preflight;
        try
        {
            preflight = await PrepareImportAsync(files, request, cancellationToken, progress => lastValidation = progress)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            ReportImportProgress(request, lastValidation is null
                ? new DatabaseImportProgress(DatabaseImportStage.SourceValidationFailed, null, 0, 0, 0, 0, 0, 0, 0, 0)
                : lastValidation with { Stage = DatabaseImportStage.SourceValidationFailed });
            throw;
        }
        var (sourceDirectory, manifest, definitionRestore, preparedCollections, preparedViews) = preflight;
        var targetDatabase = context.CreateClient().GetDatabase(request.TargetDatabase);
        var destinationNamespaces = await GetTargetNamespacesAsync(targetDatabase, cancellationToken).ConfigureAwait(false);
        var currentFingerprint = ComputeImportPreviewFingerprint(profile, request, preflight, destinationNamespaces);
        if (request.PreviewFingerprint is { } expectedFingerprint
            && !string.Equals(expectedFingerprint, currentFingerprint, StringComparison.Ordinal))
            throw new DatabaseImportPreviewStaleException();
        var existingNamespaces = destinationNamespaces.Where(item => !IsSystemNamespace(item.Name)).ToArray();
        var destinationIsEmpty = existingNamespaces.Length == 0;
        var canUpsertIntoExisting = CanUpsertIntoExistingCollections(
            request, preparedCollections, preparedViews, existingNamespaces);
        if (!destinationIsEmpty && request.DuplicatePolicy != DatabaseImportDuplicatePolicy.Upsert)
            throw new InvalidOperationException("A política Rejeitar exige um banco de destino vazio; nenhuma coleção ou view foi alterada.");
        if (!destinationIsEmpty && !canUpsertIntoExisting)
        {
            var reason = request.DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert && request.RestoreDefinitions
                ? "A restauração de definições não pode ser combinada com Upsert em coleções existentes."
                : "Upsert só pode reutilizar coleções existentes que constem no pacote; views e namespaces extras são recusados.";
            throw new InvalidOperationException(
                $"{reason} Nenhuma coleção ou view foi alterada.");
        }
        if (!destinationIsEmpty && request.RestartCheckpointId is not null)
            throw new NotSupportedException("A retomada por checkpoint não é suportada para Upsert em coleções existentes.");

        ImportCheckpoint? checkpoint = null;
        if (checkpoints is not null && destinationIsEmpty)
        {
            var sourcePathHash = ImportCheckpointRecovery.Sha256OfText(sourceDirectory);
            var sourceHash = PackageSourceHash(manifest, preparedCollections);
            var planHash = PackagePlanHash(request);
            if (request.RestartCheckpointId is { } restartId)
            {
                var pending = await checkpoints.GetPendingAsync(cancellationToken).ConfigureAwait(false);
                var existing = pending.SingleOrDefault(item => item.Id == restartId)
                    ?? throw new InvalidOperationException("Checkpoint de importação não encontrado; verifique novamente.");
                var decision = ImportCheckpointRecovery.EvaluateBound(existing, ImportCheckpointKind.LogicalPackage,
                    request.TargetDatabase, null, profile.Id, profile.SourceGenerationId,
                    sourcePathHash, sourceHash, planHash, targetIsEmpty: true);
                if (!decision.CanRestartFromBeginning)
                    throw new InvalidOperationException("O checkpoint não corresponde à fonte, ao plano ou ao destino atual; verifique novamente.");
                checkpoint = existing with
                {
                    ProcessedDocuments = 0, InsertedDocuments = 0, ModifiedDocuments = 0,
                    IgnoredDocuments = 0, State = ImportCheckpointState.Prepared,
                    UpdatedAtUtc = NextCheckpointTime(existing.UpdatedAtUtc)
                };
                await checkpoints.ResetForRestartAsync(existing, checkpoint, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                checkpoint = new ImportCheckpoint(ImportCheckpoint.CurrentVersion, Guid.NewGuid(),
                    ImportCheckpointKind.LogicalPackage, profile.Id, profile.SourceGenerationId,
                    sourcePathHash, sourceHash, planHash, request.TargetDatabase, null,
                    0, preparedCollections.Sum(item => (long)item.Manifest.Documents), 0, 0, 0,
                    ImportCheckpointState.Prepared, DateTimeOffset.UtcNow);
                await checkpoints.CreateAsync(checkpoint, cancellationToken).ConfigureAwait(false);
            }
        }
        else if (request.RestartCheckpointId is not null)
            throw new NotSupportedException("Checkpoints locais indisponíveis.");

        var createdObjects = new List<string>(preparedCollections.Count + preparedViews.Count);
        string? unconfirmedCreateNamespace = null;
        string? currentDefinitionItemId = null;
        var existingCollectionNames = existingNamespaces.Select(item => item.Name).ToHashSet(StringComparer.Ordinal);
        var existingCollectionWriteMayHaveOccurred = false;
        long totalDocuments = 0;
        long processedDocuments = 0;
        long insertedDocuments = 0;
        long modifiedDocuments = 0;
        long ignoredDocuments = 0;
        var totalImportObjects = preparedCollections.Count + preparedViews.Count;
        async Task PersistCheckpointAsync(ImportCheckpointState state)
        {
            if (checkpoint is null) return;
            checkpoint = checkpoint with
            {
                ProcessedDocuments = processedDocuments,
                InsertedDocuments = insertedDocuments,
                ModifiedDocuments = modifiedDocuments,
                IgnoredDocuments = ignoredDocuments,
                State = state,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            await checkpoints!.UpdateAsync(checkpoint, CancellationToken.None).ConfigureAwait(false);
        }
        try
        {
            ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.CreatingCollections, null, 0,
                totalImportObjects, 0, preparedCollections.Sum(item => (long)item.Manifest.Documents), 0, 0, 0, 0));
            // Create all base collections first, including collections that exported with zero documents.
            foreach (var prepared in preparedCollections)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (existingCollectionNames.Contains(prepared.Manifest.Name))
                {
                    // The collection existed at preflight and is never owned by this import.
                    continue;
                }
                var definition = definitionRestore?.Collections.GetValueOrDefault(prepared.Manifest.Name);
                if (definition is not null)
                {
                    currentDefinitionItemId = definition.ActiveCreateItemId;
                }

                // An object is owned by this import only after the server acknowledges creation.
                // An exception while the command is in flight is uncertain and must never trigger a drop.
                unconfirmedCreateNamespace = prepared.Manifest.Name;
                if (definition?.CreateCommand is { } createCommand)
                {
                    await targetDatabase.RunCommandAsync<BsonDocument>(createCommand, cancellationToken: cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    await targetDatabase.CreateCollectionAsync(prepared.Manifest.Name, cancellationToken: cancellationToken).ConfigureAwait(false);
                }

                createdObjects.Add(prepared.Manifest.Name);
                unconfirmedCreateNamespace = null;

                if (definitionRestore is not null && definition is not null)
                {
                    await VerifyRestoredCollectionDefinitionAsync(targetDatabase, definition, cancellationToken).ConfigureAwait(false);
                    definitionRestore.Tracker.Mark(definition.OptionsItemId,
                        HasCollectionOptions(definition.Options) ? DatabaseDefinitionRestoreStatus.Restored : DatabaseDefinitionRestoreStatus.Omitted);
                    if (definition.ValidatorItemId is not null)
                    {
                        definitionRestore.Tracker.Mark(definition.ValidatorItemId, DatabaseDefinitionRestoreStatus.Restored);
                    }
                }

                currentDefinitionItemId = null;
            }

            // Collections and their documents are restored before views, so no view is ever bulk-written as data.
            foreach (var prepared in preparedCollections)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                await using var stream = await OpenImportReadStreamAsync(files, prepared.FilePath, cancellationToken).ConfigureAwait(false);
                await using var hashingStream = new DatabaseExportImportHashingReadStream(stream, hash);
                var reader = new ExtendedJsonArrayReader(hashingStream, prepared.FilePath, MaximumDocumentJsonBytes);
                var collection = targetDatabase.GetCollection<BsonDocument>(prepared.Manifest.Name);
                var batch = new List<WriteModel<BsonDocument>>(MaximumBatchDocuments);
                var batchBytes = 0;
                var documentCount = 0;
                ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.ImportingDocuments, prepared.Manifest.Name,
                    createdObjects.Count, totalImportObjects, processedDocuments, preparedCollections.Sum(item => (long)item.Manifest.Documents),
                    insertedDocuments, modifiedDocuments, ignoredDocuments, 0));
                while (await reader.ReadNextAsync(cancellationToken).ConfigureAwait(false) is { } document)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var bsonBytes = EnsureBsonDocumentSize(document, prepared.FilePath);
                    WriteModel<BsonDocument> model = request.DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert
                        ? CreateUpsertModel(document)
                        : new InsertOneModel<BsonDocument>(document);
                    if (batch.Count > 0 && (batch.Count >= MaximumBatchDocuments || batchBytes + bsonBytes > MaximumBatchBytes))
                    {
                        if (existingCollectionNames.Contains(prepared.Manifest.Name))
                            existingCollectionWriteMayHaveOccurred = true;
                        var result = await collection.BulkWriteAsync(batch, new BulkWriteOptions { IsOrdered = true }, cancellationToken).ConfigureAwait(false);
                        AccumulateImportWriteResult(request.DuplicatePolicy, result, ref insertedDocuments, ref modifiedDocuments, ref ignoredDocuments);
                        processedDocuments += batch.Count;
                        await PersistCheckpointAsync(ImportCheckpointState.Writing).ConfigureAwait(false);
                        ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.ImportingDocuments, prepared.Manifest.Name,
                            createdObjects.Count, totalImportObjects, processedDocuments, preparedCollections.Sum(item => (long)item.Manifest.Documents),
                            insertedDocuments, modifiedDocuments, ignoredDocuments, 0));
                        batch.Clear();
                        batchBytes = 0;
                    }
                    batch.Add(model);
                    batchBytes += bsonBytes;
                    documentCount++;
                }

                if (batch.Count > 0)
                {
                    if (existingCollectionNames.Contains(prepared.Manifest.Name))
                        existingCollectionWriteMayHaveOccurred = true;
                    var result = await collection.BulkWriteAsync(batch, new BulkWriteOptions { IsOrdered = true }, cancellationToken).ConfigureAwait(false);
                    AccumulateImportWriteResult(request.DuplicatePolicy, result, ref insertedDocuments, ref modifiedDocuments, ref ignoredDocuments);
                    processedDocuments += batch.Count;
                    await PersistCheckpointAsync(ImportCheckpointState.Writing).ConfigureAwait(false);
                    ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.ImportingDocuments, prepared.Manifest.Name,
                        createdObjects.Count, totalImportObjects, processedDocuments, preparedCollections.Sum(item => (long)item.Manifest.Documents),
                        insertedDocuments, modifiedDocuments, ignoredDocuments, 0));
                }

                var actualHash = Convert.ToHexStringLower(hash.GetHashAndReset());
                if (documentCount != prepared.Manifest.Documents
                    || !string.Equals(actualHash, prepared.FirstPassSha256, StringComparison.Ordinal))
                    throw new ArgumentException(
                        $"O arquivo {Path.GetFileName(prepared.FilePath)} mudou entre a pré-validação e a importação, ou contém quantidade incompatível de documentos.",
                        nameof(request));
                if (manifest.FormatVersion >= 3 && !string.Equals(actualHash, prepared.Manifest.Sha256, StringComparison.Ordinal))
                    throw new ArgumentException($"O arquivo {Path.GetFileName(prepared.FilePath)} não corresponde ao SHA-256 declarado no manifesto.", nameof(request));

                totalDocuments += documentCount;
            }

            if (definitionRestore is not null)
            {
                foreach (var collectionDefinition in definitionRestore.Collections.Values)
                {
                    foreach (var index in collectionDefinition.Indexes)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        currentDefinitionItemId = index.ItemId;
                        var collection = targetDatabase.GetCollection<BsonDocument>(collectionDefinition.Snapshot.Name);
                        await targetDatabase.RunCommandAsync<BsonDocument>(index.CreateCommand!, cancellationToken: cancellationToken).ConfigureAwait(false);
                        await VerifyRestoredIndexAsync(collection, index, cancellationToken).ConfigureAwait(false);
                        definitionRestore.Tracker.Mark(index.ItemId, DatabaseDefinitionRestoreStatus.Restored);
                        currentDefinitionItemId = null;
                    }
                }
            }

            foreach (var view in preparedViews)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.CreatingViews, view.Name,
                    createdObjects.Count, totalImportObjects, processedDocuments, preparedCollections.Sum(item => (long)item.Manifest.Documents),
                    insertedDocuments, modifiedDocuments, ignoredDocuments, 0));
                var pipeline = PipelineDefinition<BsonDocument, BsonDocument>.Create(view.Pipeline);
                if (definitionRestore is not null)
                {
                    currentDefinitionItemId = DefinitionRestoreTracker.ViewItemId(view.Name);
                }

                unconfirmedCreateNamespace = view.Name;
                await targetDatabase.CreateViewAsync<BsonDocument, BsonDocument>(
                    view.Name,
                    view.ViewOn,
                    pipeline,
                    new CreateViewOptions<BsonDocument> { Collation = view.Collation },
                    cancellationToken).ConfigureAwait(false);
                createdObjects.Add(view.Name);
                unconfirmedCreateNamespace = null;
                if (definitionRestore is not null)
                {
                    await VerifyRestoredViewAsync(targetDatabase, view, cancellationToken).ConfigureAwait(false);
                    definitionRestore.Tracker.Mark(currentDefinitionItemId!, DatabaseDefinitionRestoreStatus.Restored);
                }

                currentDefinitionItemId = null;
            }
        }
        catch (Exception importFailure)
        {
            var cleanupFailures = new List<Exception>();
            ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.CleaningUp, null, createdObjects.Count,
                totalImportObjects, processedDocuments, preparedCollections.Sum(item => (long)item.Manifest.Documents),
                insertedDocuments, modifiedDocuments, ignoredDocuments, Math.Max(1, preparedCollections.Sum(item => (long)item.Manifest.Documents) - processedDocuments), true));
            foreach (var name in createdObjects.AsEnumerable().Reverse())
            {
                try
                {
                    await targetDatabase.DropCollectionAsync(name, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception cleanupFailure)
                {
                    cleanupFailures.Add(cleanupFailure);
                }
            }

            if (cleanupFailures.Count > 0 || unconfirmedCreateNamespace is not null || existingCollectionWriteMayHaveOccurred)
            {
                ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.Failed, null, createdObjects.Count,
                    totalImportObjects, processedDocuments, preparedCollections.Sum(item => (long)item.Manifest.Documents),
                    insertedDocuments, modifiedDocuments, ignoredDocuments, 1, true));
                if (checkpoint is not null)
                {
                    try { await PersistCheckpointAsync(ImportCheckpointState.NeedsReview).ConfigureAwait(false); }
                    catch (Exception checkpointFailure) { cleanupFailures.Add(checkpointFailure); }
                }
                var aggregateFailure = new AggregateException(
                    unconfirmedCreateNamespace is null
                        ? existingCollectionWriteMayHaveOccurred
                            ? "A importação falhou após iniciar escrita em coleção preexistente; ela pode conter alterações parciais. Estruturas novas podem não ter sido totalmente limpas."
                            : "A importação falhou e a limpeza das estruturas criadas ficou incompleta; o destino pode conter dados parciais."
                        : "A confirmação de criação de uma estrutura não foi recebida; o destino pode conter estado parcial que exige revisão.",
                    [importFailure, .. cleanupFailures]);
                if (definitionRestore is not null)
                {
                    definitionRestore.Tracker.FailAndBlock(currentDefinitionItemId,
                        unconfirmedCreateNamespace is null || GetDefinitionFailureCode(importFailure) == "DefinitionConflict"
                            ? GetDefinitionFailureCode(importFailure) : "CreateOutcomeUnknown");
                    throw new DatabaseDefinitionRestoreException(
                        unconfirmedCreateNamespace is null
                            ? "A restauração de definições falhou e a limpeza ficou incompleta; o destino pode conter dados ou definições parciais."
                            : "A confirmação de criação de uma estrutura não foi recebida; o destino exige revisão manual.",
                        definitionRestore.Tracker.Build(),
                        true,
                        aggregateFailure);
                }

                throw aggregateFailure;
            }

            if (checkpoint is not null)
            {
                try { await checkpoints!.CompleteAsync(checkpoint.Id, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception checkpointFailure)
                {
                    throw new AggregateException(
                        "A importação falhou e a limpeza foi confirmada, mas o checkpoint não pôde ser concluído.",
                        importFailure, checkpointFailure);
                }
            }
            ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.Failed, null, createdObjects.Count,
                totalImportObjects, processedDocuments, preparedCollections.Sum(item => (long)item.Manifest.Documents),
                insertedDocuments, modifiedDocuments, ignoredDocuments, 1, false));
            if (definitionRestore is not null)
            {
                definitionRestore.Tracker.FailAndBlock(currentDefinitionItemId, GetDefinitionFailureCode(importFailure));
                throw new DatabaseDefinitionRestoreException(
                    "A restauração de definições foi interrompida; as estruturas criadas foram removidas.",
                    definitionRestore.Tracker.Build(),
                    false,
                    importFailure);
            }

            throw;
        }

        if (checkpoint is not null)
        {
            try { await checkpoints!.CompleteAsync(checkpoint.Id, CancellationToken.None).ConfigureAwait(false); }
            catch (Exception checkpointFailure)
            {
                ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.Failed, null, totalImportObjects,
                    totalImportObjects, processedDocuments, checkpoint.TotalDocuments,
                    insertedDocuments, modifiedDocuments, ignoredDocuments, 0, true));
                throw new InvalidOperationException(
                    "Os dados foram importados, mas o checkpoint não pôde ser concluído. Confira o destino antes de tentar novamente.",
                    checkpointFailure);
            }
        }
        ReportImportProgress(request, new DatabaseImportProgress(DatabaseImportStage.Completed, null, totalImportObjects,
            totalImportObjects, totalDocuments, totalDocuments, insertedDocuments, modifiedDocuments, ignoredDocuments, 0));
        return new DatabaseImportResult(sourceDirectory, request.TargetDatabase, preparedCollections.Count + preparedViews.Count, totalDocuments)
        {
            DefinitionRestoreReport = definitionRestore?.Tracker.Build()
        };
    }

    private static string PackageSourceHash(ExportManifest manifest, IReadOnlyList<PreparedCollection> collections) =>
        ImportCheckpointRecovery.Sha256OfText(JsonSerializer.Serialize(new
        {
            Manifest = manifest,
            Files = collections.Select(item => new { item.Manifest.Name, item.FirstPassSha256 }).ToArray()
        }));

    private static string PackagePlanHash(DatabaseImportRequest request) =>
        ImportCheckpointRecovery.Sha256OfText(JsonSerializer.Serialize(new
        {
            request.TargetDatabase, request.DuplicatePolicy, request.RestoreDefinitions
        }));

    private static DateTimeOffset NextCheckpointTime(DateTimeOffset previous) =>
        DateTimeOffset.UtcNow > previous ? DateTimeOffset.UtcNow : previous.AddTicks(1);

    private static async Task<bool> IsTargetEmptyAsync(IMongoDatabase database, CancellationToken cancellationToken)
    {
        var namespaces = await GetTargetNamespacesAsync(database, cancellationToken).ConfigureAwait(false);
        return !namespaces.Any(item => !IsSystemNamespace(item.Name));
    }

    internal static async Task<List<TargetNamespace>> GetTargetNamespacesAsync(IMongoDatabase database,
        CancellationToken cancellationToken)
    {
        using var cursor = await database.ListCollectionsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        var namespaces = new List<TargetNamespace>();
        while (await cursor.MoveNextAsync(cancellationToken).ConfigureAwait(false))
        {
            foreach (var info in cursor.Current)
            {
                var name = info.GetValue("name", BsonNull.Value);
                if (name.BsonType != BsonType.String || string.IsNullOrWhiteSpace(name.AsString))
                    continue;
                var typeValue = info.GetValue("type", BsonNull.Value);
                var type = typeValue.BsonType == BsonType.String ? typeValue.AsString : "unknown";
                namespaces.Add(new TargetNamespace(name.AsString, type));
            }
        }
        return namespaces.DistinctBy(item => item.Name, StringComparer.Ordinal)
            .OrderBy(item => item.Name, StringComparer.Ordinal).ToList();
    }

    internal static bool CanUpsertIntoExistingCollections(DatabaseImportRequest request,
        IReadOnlyCollection<PreparedCollection> collections, IReadOnlyCollection<PreparedView> views,
        TargetNamespace[] existingNamespaces)
    {
        if (request.DuplicatePolicy != DatabaseImportDuplicatePolicy.Upsert
            || request.RestoreDefinitions
            || existingNamespaces.Length == 0)
            return false;

        var packageCollections = collections.Select(item => item.Manifest.Name).ToHashSet(StringComparer.Ordinal);
        var packageViews = views.Select(item => item.Name).ToHashSet(StringComparer.Ordinal);
        return existingNamespaces.All(item => item.Type == "collection"
            && packageCollections.Contains(item.Name)
            && !packageViews.Contains(item.Name));
    }

    internal static string ComputeImportPreviewFingerprint(ConnectionProfile profile,
        DatabaseImportRequest request, PreparedImport preflight, IReadOnlyCollection<TargetNamespace> destinationNamespaces) =>
        ImportCheckpointRecovery.Sha256OfText(JsonSerializer.Serialize(new
        {
            ProfileId = profile.Id,
            profile.SourceGenerationId,
            profile.Endpoint,
            profile.TargetHost,
            profile.Environment,
            SourceDirectory = preflight.SourceDirectory,
            Source = PackageSourceHash(preflight.Manifest, preflight.Collections),
            request.TargetDatabase,
            request.DuplicatePolicy,
            request.RestoreDefinitions,
            DestinationNamespaces = destinationNamespaces.OrderBy(item => item.Name, StringComparer.Ordinal)
                .Select(item => new { item.Name, item.Type }).ToArray()
        }));

    private static async Task<PreparedImport> PrepareImportAsync(IMongoDatabaseExportFileAccess files,
        DatabaseImportRequest request, CancellationToken cancellationToken, Action<DatabaseImportProgress>? observeValidation = null)
    {
        request.Validate();
        var sourceDirectory = files.NormalizePath(request.SourceDirectory);
        if (!Path.IsPathFullyQualified(sourceDirectory))
            throw new InvalidOperationException("O adapter de arquivos precisa retornar uma pasta de origem absoluta.");
        if (!files.DirectoryExists(sourceDirectory))
            throw new DirectoryNotFoundException($"A pasta de origem não existe: {sourceDirectory}");
        var manifestPath = Path.Combine(sourceDirectory, "manifest.json");
        if (!files.FileExists(manifestPath))
            throw new FileNotFoundException("O manifesto da exportação não foi encontrado.", manifestPath);

        var manifest = await ReadExportManifestAsync(files, manifestPath, cancellationToken).ConfigureAwait(false);
        var definitionRestore = PrepareDefinitionRestore(request, manifest);
        if (request.DuplicatePolicy == DatabaseImportDuplicatePolicy.Reject
            && manifest.Collections.Sum(collection => (long)collection.Documents) > MaximumRejectPreflightDocuments)
            throw new ArgumentException("A política Rejeitar limita a pré-validação a 1.000.000 de documentos por pacote.", nameof(request));
        var preparedCollections = new List<PreparedCollection>(manifest.Collections.Count);
        long preflightDocuments = 0;
        var totalCollections = manifest.Collections.Count + (manifest.Views?.Count ?? 0);
        var totalDocuments = manifest.Collections.Sum(item => (long)item.Documents);
        void ReportValidation(string? collectionName)
        {
            var progress = new DatabaseImportProgress(DatabaseImportStage.Validating, collectionName, 0,
                totalCollections, preflightDocuments, totalDocuments, 0, 0, 0, 0);
            observeValidation?.Invoke(progress);
            ReportImportProgress(request, progress);
        }
        ReportValidation(null);

        // Full source and duplicate-id preflight runs before any Mongo client is requested.
        foreach (var sourceCollection in manifest.Collections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sourceFile = GetSafeExportFilePath(files, sourceDirectory, sourceCollection.File);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using var stream = await OpenImportReadStreamAsync(files, sourceFile, cancellationToken).ConfigureAwait(false);
            await using var hashingStream = new DatabaseExportImportHashingReadStream(stream, hash);
            var reader = new ExtendedJsonArrayReader(hashingStream, sourceFile, MaximumDocumentJsonBytes);
            var documentCount = 0;
            HashSet<DatabaseExportImportIdFingerprint>? seenIds = request.DuplicatePolicy == DatabaseImportDuplicatePolicy.Reject ? [] : null;
            while (await reader.ReadNextAsync(cancellationToken).ConfigureAwait(false) is { } document)
            {
                cancellationToken.ThrowIfCancellationRequested();
                EnsureBsonDocumentSize(document, sourceFile);
                var id = GetRequiredId(document);
                if (seenIds is not null && !seenIds.Add(Fingerprint(id)))
                    throw new ArgumentException($"O arquivo {Path.GetFileName(sourceFile)} contém _id duplicado; nenhum acesso MongoDB foi iniciado.", nameof(request));
                documentCount++;
                preflightDocuments++;
                if (documentCount == 1 || documentCount % 250 == 0 || documentCount == sourceCollection.Documents)
                    ReportValidation(sourceCollection.Name);
                if (seenIds is not null && preflightDocuments > MaximumRejectPreflightDocuments)
                    throw new ArgumentException("A política Rejeitar limita a pré-validação a 1.000.000 de documentos por pacote.", nameof(request));
            }

            var actualHash = Convert.ToHexStringLower(hash.GetHashAndReset());
            if (documentCount != sourceCollection.Documents)
                throw new ArgumentException(
                    $"O arquivo {Path.GetFileName(sourceFile)} contém {documentCount} documento(s), mas o manifesto declara {sourceCollection.Documents}.",
                    nameof(request));
            if (manifest.FormatVersion >= 3 && !string.Equals(actualHash, sourceCollection.Sha256, StringComparison.Ordinal))
                throw new ArgumentException($"O arquivo {Path.GetFileName(sourceFile)} não corresponde ao SHA-256 declarado no manifesto.", nameof(request));
            preparedCollections.Add(new PreparedCollection(sourceCollection, sourceFile, actualHash));
        }

        var preparedViews = PrepareViews(request.TargetDatabase, manifest);
        return new PreparedImport(sourceDirectory, manifest, definitionRestore, preparedCollections, preparedViews);
    }

    private static void AccumulateImportWriteResult(DatabaseImportDuplicatePolicy policy, BulkWriteResult<BsonDocument> result,
        ref long inserted, ref long modified, ref long ignored)
    {
        if (policy == DatabaseImportDuplicatePolicy.Reject)
        {
            inserted += result.InsertedCount;
            return;
        }

        inserted += result.Upserts.Count;
        modified += result.ModifiedCount;
        ignored += Math.Max(0, result.MatchedCount - result.ModifiedCount);
    }

    private static void ReportImportProgress(DatabaseImportRequest request, DatabaseImportProgress progress)
    {
        try { request.Progress?.Report(progress); }
        catch { /* Optional progress observers must never change import success or cleanup behavior. */ }
    }

    internal static List<PreparedView> PrepareViews(string targetDatabase, ExportManifest manifest)
    {
        var views = manifest.Views ?? [];
        var collectionNames = manifest.Collections.Select(collection => collection.Name).ToHashSet(StringComparer.Ordinal);
        var byName = new Dictionary<string, PreparedView>(StringComparer.Ordinal);
        foreach (var view in views)
        {
            if (string.IsNullOrWhiteSpace(view.Name) || string.IsNullOrWhiteSpace(view.ViewOn)
                || IsSystemNamespace(view.Name) || IsSystemNamespace(view.ViewOn)
                || view.Pipeline is null || view.Pipeline.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("O manifesto contém uma definição de view inválida.", nameof(manifest));
            }

            var pipelineDocs = new List<BsonDocument>(view.Pipeline.Count);
            foreach (var stageJson in view.Pipeline)
            {
                var stage = ParseJsonDocument(stageJson, "estágio da view");
                pipelineDocs.Add(stage);
            }

            var pipelineJson = "[" + string.Join(",", view.Pipeline) + "]";
            _ = new CollectionCreateRequest(targetDatabase, view.Name, ViewOn: view.ViewOn, ViewPipelineJson: pipelineJson, CollationJson: view.Collation).Validate();
            var collationDocument = view.Collation is null ? null : ParseJsonDocument(view.Collation, "collation da view");
            var collation = collationDocument is null ? null : Collation.FromBsonDocument(collationDocument);
            if (!byName.TryAdd(view.Name, new PreparedView(view.Name, view.ViewOn, pipelineDocs.ToArray(), collation, collationDocument)))
                throw new ArgumentException("O manifesto contém nomes de view duplicados.", nameof(manifest));
        }

        if (collectionNames.Overlaps(byName.Keys))
            throw new ArgumentException("O manifesto repete o nome entre coleção e view.", nameof(manifest));

        var allSources = collectionNames.Concat(byName.Keys).ToHashSet(StringComparer.Ordinal);
        foreach (var view in byName.Values)
        {
            if (!allSources.Contains(view.ViewOn))
                throw new ArgumentException($"A view {view.Name} aponta para origem ausente no manifesto: {view.ViewOn}.", nameof(manifest));
        }

        var ordered = new List<PreparedView>(byName.Count);
        var remaining = new HashSet<string>(byName.Keys, StringComparer.Ordinal);
        while (remaining.Count > 0)
        {
            var ready = remaining
                .Where(name => !remaining.Contains(byName[name].ViewOn))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();
            if (ready.Length == 0)
                throw new ArgumentException("O manifesto contém dependências cíclicas entre views.", nameof(manifest));
            foreach (var name in ready)
            {
                ordered.Add(byName[name]);
                remaining.Remove(name);
            }
        }

        return ordered;
    }

    internal static PreparedDefinitionRestore? PrepareDefinitionRestore(DatabaseImportRequest request, ExportManifest manifest)
    {
        if (!request.RestoreDefinitions)
        {
            return null;
        }

        if (manifest.Definitions is not null)
        {
            try
            {
                manifest.Definitions.Validate();
                ValidateDefinitionManifestConsistency(manifest);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                throw new ArgumentException("O manifesto contém definições inválidas ou inconsistentes; nenhum acesso MongoDB foi iniciado.", nameof(manifest), exception);
            }
        }

        if (manifest.FormatVersion < 3 || manifest.Definitions is null)
        {
            throw new DatabaseDefinitionRestoreException(
                "O pacote não contém metadados de definições compatíveis; a restauração foi recusada antes de acessar o MongoDB.",
                new DatabaseDefinitionRestoreReport([]),
                false);
        }

        var tracker = new DefinitionRestoreTracker(manifest.Definitions);
        var collectionPlans = new Dictionary<string, PreparedCollectionDefinition>(StringComparer.Ordinal);
        try
        {
            foreach (var snapshot in manifest.Definitions.Collections)
            {
                var options = BsonDocument.Parse(IdentifierRepresentationService.RewriteConstructors(snapshot.OptionsJson));
                var createCommand = BuildCreateCollectionCommand(snapshot, options);
                var optionItemId = DefinitionRestoreTracker.OptionsItemId(snapshot.Name);
                var validatorItemId = snapshot.Validation is null ? null : DefinitionRestoreTracker.ValidatorItemId(snapshot.Name);
                var indexes = new List<PreparedIndexDefinition>(snapshot.Indexes.Count);
                foreach (var index in snapshot.Indexes)
                {
                    var keys = ParseJsonDocument(index.KeysJson, "chaves de índice");
                    var indexOptions = BsonDocument.Parse(IdentifierRepresentationService.RewriteConstructors(index.OptionsJson));
                    var defaultIdIndex = IsDefaultIdIndex(index, keys, indexOptions);
                    if (string.Equals(index.Name, "_id_", StringComparison.Ordinal) && !defaultIdIndex)
                    {
                        tracker.MarkFailed(DefinitionRestoreTracker.IndexItemId(snapshot.Name, index.Name), "DefinitionConflict", DatabaseDefinitionCollision.Conflicting);
                        throw new InvalidOperationException("O pacote contém uma definição conflitante para o índice obrigatório _id_.");
                    }
                    if (defaultIdIndex)
                    {
                        tracker.Mark(DefinitionRestoreTracker.IndexItemId(snapshot.Name, index.Name),
                            DatabaseDefinitionRestoreStatus.Omitted, DatabaseDefinitionCollision.Identical);
                        continue;
                    }

                    var createIndexes = BuildCreateIndexesCommand(snapshot.Name, index.Name, keys, indexOptions);
                    indexes.Add(new PreparedIndexDefinition(index, DefinitionRestoreTracker.IndexItemId(snapshot.Name, index.Name), createIndexes));
                }

                collectionPlans.Add(snapshot.Name, new PreparedCollectionDefinition(snapshot, options, createCommand,
                    optionItemId, validatorItemId, indexes));
                if (!HasCollectionOptions(options))
                    tracker.Mark(optionItemId, DatabaseDefinitionRestoreStatus.Omitted);
            }

            return new PreparedDefinitionRestore(collectionPlans, tracker);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or FormatException or BsonException)
        {
            tracker.FailAndBlock(null, "DefinitionPreflightRejected");
            throw new DatabaseDefinitionRestoreException(
                "Uma definição do pacote não é suportada ou não passou no preflight; nenhuma escrita MongoDB foi iniciada.",
                tracker.Build(),
                false,
                exception);
        }
    }

    private static void ValidateDefinitionManifestConsistency(ExportManifest manifest)
    {
        var definitions = manifest.Definitions!;
        var exportedCollections = manifest.Collections.Select(collection => collection.Name).ToHashSet(StringComparer.Ordinal);
        if (!definitions.Collections.Select(collection => collection.Name).ToHashSet(StringComparer.Ordinal).SetEquals(exportedCollections))
            throw new ArgumentException("As definições de coleção não correspondem às coleções exportadas.", nameof(manifest));

        var legacyViews = manifest.Views ?? [];
        if (definitions.Views.Count != legacyViews.Count)
            throw new ArgumentException("As definições de view não correspondem à seção de views do pacote.", nameof(manifest));

        foreach (var view in definitions.Views)
        {
            var legacy = legacyViews.SingleOrDefault(candidate => string.Equals(candidate.Name, view.Name, StringComparison.Ordinal));
            if (legacy is null || !string.Equals(legacy.ViewOn, view.ViewOn, StringComparison.Ordinal)
                || !string.Equals("[" + string.Join(",", legacy.Pipeline) + "]", view.PipelineJson, StringComparison.Ordinal)
                || !string.Equals(legacy.Collation, view.CollationJson, StringComparison.Ordinal))
                throw new ArgumentException("As definições tipadas de view divergem da seção compatível do pacote.", nameof(manifest));
        }
    }

    private static BsonDocument? BuildCreateCollectionCommand(CollectionDefinitionSnapshot snapshot, BsonDocument options)
    {
        var allowedOptions = new HashSet<string>(["capped", "size", "max", "collation"], StringComparer.Ordinal);
        if (options.Names.Any(name => !allowedOptions.Contains(name)))
            throw new InvalidOperationException("A coleção contém opções que ainda não podem ser restauradas com segurança.");
        if (options.TryGetValue("capped", out var capped) && !capped.IsBoolean)
            throw new InvalidOperationException("A opção capped da coleção precisa ser booleana.");
        if ((options.Contains("size") || options.Contains("max"))
            && (!options.TryGetValue("capped", out capped) || !capped.IsBoolean || !capped.AsBoolean))
            throw new InvalidOperationException("As opções size/max só podem ser restauradas para coleção capped.");
        if (options.TryGetValue("size", out var size) && (!size.IsNumeric || size.ToDouble() <= 0)
            || options.TryGetValue("max", out var max) && (!max.IsNumeric || max.ToDouble() <= 0))
            throw new InvalidOperationException("As opções size/max da coleção precisam ser números positivos.");
        if (options.TryGetValue("collation", out var collation) && !collation.IsBsonDocument)
            throw new InvalidOperationException("A collation da coleção precisa ser um documento.");

        if (snapshot.Validation is null && !HasCollectionOptions(options))
            return null;

        var command = new BsonDocument("create", snapshot.Name);
        foreach (var option in options)
            command.Add(option.Name, option.Value.DeepClone());
        if (snapshot.Validation is { } validation)
        {
            command["validator"] = BsonDocument.Parse(IdentifierRepresentationService.RewriteConstructors(validation.ValidatorJson));
            command["validationLevel"] = validation.ValidationLevel.ToString().ToLowerInvariant();
            command["validationAction"] = validation.ValidationAction.ToString().ToLowerInvariant();
        }

        return command;
    }

    private static bool HasCollectionOptions(BsonDocument options) => options.ElementCount > 0;

    internal static bool IsDefaultIdIndex(IndexDefinitionSnapshot index, BsonDocument keys, BsonDocument options) =>
        string.Equals(index.Name, "_id_", StringComparison.Ordinal)
        && keys.ElementCount == 1
        && keys.GetElement(0).Name == "_id"
        && keys.GetElement(0).Value == 1
        && (options.ElementCount == 0
            || options.ElementCount == 1 && options.TryGetValue("unique", out var unique) && unique.IsBoolean && unique.AsBoolean);

    private static string GetDefinitionFailureCode(Exception exception) =>
        exception is MongoCommandException { Code: 48 or 85 or 86 } ? "DefinitionConflict" : "RestoreAborted";

    private static BsonDocument BuildCreateIndexesCommand(string collection, string indexName, BsonDocument keys, BsonDocument options)
    {
        var allowedOptions = new HashSet<string>([
            "unique", "sparse", "expireAfterSeconds", "partialFilterExpression", "collation", "hidden",
            "wildcardProjection", "weights", "default_language", "language_override", "textIndexVersion",
            "2dsphereIndexVersion", "bits", "min", "max", "bucketSize", "sphereIndexVersion"
        ], StringComparer.Ordinal);
        if (options.Names.Any(name => !allowedOptions.Contains(name)))
            throw new InvalidOperationException("O índice contém opções que ainda não podem ser restauradas com segurança.");

        var spec = new BsonDocument("key", keys.DeepClone()).Add("name", indexName);
        foreach (var option in options)
            spec.Add(option.Name, option.Value.DeepClone());
        return new BsonDocument("createIndexes", collection).Add("indexes", new BsonArray { spec });
    }

    private static async Task VerifyRestoredCollectionDefinitionAsync(IMongoDatabase database, PreparedCollectionDefinition expected, CancellationToken cancellationToken)
    {
        if (!HasCollectionOptions(expected.Options) && expected.Snapshot.Validation is null)
            return;

        using var cursor = await database.ListCollectionsAsync(new ListCollectionsOptions { Filter = new BsonDocument("name", expected.Snapshot.Name) }, cancellationToken).ConfigureAwait(false);
        BsonDocument? definition = null;
        while (await cursor.MoveNextAsync(cancellationToken).ConfigureAwait(false))
        {
            definition = cursor.Current.FirstOrDefault();
            if (definition is not null)
                break;
        }

        if (definition is null || !definition.TryGetValue("options", out var optionsValue) || !optionsValue.IsBsonDocument)
            throw new InvalidOperationException("A releitura das opções da coleção não retornou a definição esperada.");
        var actualOptions = optionsValue.AsBsonDocument;
        foreach (var expectedOption in expected.Options)
        {
            if (!actualOptions.TryGetValue(expectedOption.Name, out var actualValue) || actualValue != expectedOption.Value)
                throw new InvalidOperationException("A releitura das opções da coleção divergiu do pacote.");
        }

        if (expected.Snapshot.Validation is { } validation)
        {
            var expectedValidator = BsonDocument.Parse(IdentifierRepresentationService.RewriteConstructors(validation.ValidatorJson));
            if (!actualOptions.TryGetValue("validator", out var validator) || !validator.IsBsonDocument || validator.AsBsonDocument != expectedValidator
                || !actualOptions.TryGetValue("validationLevel", out var level) || !string.Equals(level.AsString, validation.ValidationLevel.ToString(), StringComparison.OrdinalIgnoreCase)
                || !actualOptions.TryGetValue("validationAction", out var action) || !string.Equals(action.AsString, validation.ValidationAction.ToString(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("A releitura do validador divergiu do pacote.");
        }
    }

    private static async Task VerifyRestoredIndexAsync(IMongoCollection<BsonDocument> collection, PreparedIndexDefinition expected, CancellationToken cancellationToken)
    {
        using var cursor = await collection.Indexes.ListAsync(cancellationToken).ConfigureAwait(false);
        var expectedKeys = BsonDocument.Parse(expected.Snapshot.KeysJson);
        var found = false;
        while (await cursor.MoveNextAsync(cancellationToken).ConfigureAwait(false))
        {
            foreach (var actual in cursor.Current)
            {
                if (!actual.TryGetValue("name", out var name) || !name.IsString || name.AsString != expected.Snapshot.Name)
                    continue;
                if (!actual.TryGetValue("key", out var actualKeys) || !actualKeys.IsBsonDocument || actualKeys.AsBsonDocument != expectedKeys)
                    throw new InvalidOperationException("A releitura do índice restaurado divergiu do pacote.");
                var actualOptions = actual.DeepClone().AsBsonDocument;
                foreach (var generated in GeneratedIndexFields)
                    actualOptions.Remove(generated);
                var expectedOptions = BsonDocument.Parse(IdentifierRepresentationService.RewriteConstructors(expected.Snapshot.OptionsJson));
                if (actualOptions != expectedOptions)
                    throw new InvalidOperationException("A releitura das opções do índice divergiu do pacote.");
                found = true;
                break;
            }
        }

        if (!found)
            throw new InvalidOperationException("O índice solicitado não apareceu na releitura após a criação.");
    }

    private static async Task VerifyRestoredViewAsync(IMongoDatabase database, PreparedView expected, CancellationToken cancellationToken)
    {
        using var cursor = await database.ListCollectionsAsync(new ListCollectionsOptions { Filter = new BsonDocument("name", expected.Name) }, cancellationToken).ConfigureAwait(false);
        BsonDocument? definition = null;
        while (await cursor.MoveNextAsync(cancellationToken).ConfigureAwait(false))
        {
            definition = cursor.Current.FirstOrDefault();
            if (definition is not null)
                break;
        }

        if (definition is null || !definition.TryGetValue("type", out var type) || !type.IsString || type.AsString != "view"
            || !definition.TryGetValue("options", out var options) || !options.IsBsonDocument
            || !options.AsBsonDocument.TryGetValue("viewOn", out var viewOn) || !viewOn.IsString || viewOn.AsString != expected.ViewOn
            || !options.AsBsonDocument.TryGetValue("pipeline", out var pipeline) || !pipeline.IsBsonArray
            || !pipeline.AsBsonArray.SequenceEqual(expected.Pipeline))
            throw new InvalidOperationException("A releitura da view restaurada divergiu do pacote.");
        var hasCollation = options.AsBsonDocument.TryGetValue("collation", out var collation);
        if (expected.CollationDocument is null ? hasCollation : !hasCollation || !collation.IsBsonDocument || collation.AsBsonDocument != expected.CollationDocument)
            throw new InvalidOperationException("A releitura da collation da view divergiu do pacote.");
    }

    private static BsonDocument ParseJsonDocument(string json, string component)
    {
        try
        {
            return BsonDocument.Parse(IdentifierRepresentationService.RewriteConstructors(json));
        }
        catch (FormatException exception)
        {
            throw new ArgumentException($"O {component} do manifesto não contém JSON BSON válido.", component, exception);
        }
    }

    internal static Task<Stream> OpenImportReadStreamAsync(
        IMongoDatabaseExportFileAccess files,
        string path,
        CancellationToken cancellationToken)
    {
        if (files is IStreamingMongoDatabaseExportFileAccess streaming)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(streaming.OpenRead(path));
        }

        throw new NotSupportedException(
            "A importação incremental exige que o adapter de arquivos implemente IStreamingMongoDatabaseExportFileAccess.");
    }

    private static ReplaceOneModel<BsonDocument> CreateUpsertModel(BsonDocument document)
    {
        var id = GetRequiredId(document);
        return new ReplaceOneModel<BsonDocument>(new BsonDocument("_id", id), document) { IsUpsert = true };
    }

    private static BsonValue GetRequiredId(BsonDocument document) =>
        document.TryGetValue("_id", out var id)
            ? id
            : throw new ArgumentException("Todo documento importado precisa conter _id.", nameof(document));

    private static DatabaseExportImportIdFingerprint Fingerprint(BsonValue id)
    {
        // Canonical BSON retains type. A SHA-256 collision can only reject a valid source, never permit a duplicate.
        var hash = SHA256.HashData(new BsonDocument("_id", NormalizeIdForFingerprint(id)).ToBson());
        return new DatabaseExportImportIdFingerprint(
            BinaryPrimitives.ReadUInt64LittleEndian(hash.AsSpan(0, 8)),
            BinaryPrimitives.ReadUInt64LittleEndian(hash.AsSpan(8, 8)),
            BinaryPrimitives.ReadUInt64LittleEndian(hash.AsSpan(16, 8)),
            BinaryPrimitives.ReadUInt64LittleEndian(hash.AsSpan(24, 8)));
    }

    private static BsonValue NormalizeIdForFingerprint(BsonValue value)
    {
        if (value is BsonInt32 or BsonInt64 or BsonDouble or BsonDecimal128)
        {
            // MongoDB compares numeric BSON types by value. Double conversion can merge distinct
            // large/precise numbers; that only causes a conservative preflight rejection.
            var number = value.ToDouble();
            return new BsonDouble(double.IsNaN(number) ? double.NaN : number == 0 ? 0 : number);
        }

        if (value is BsonDocument document)
        {
            var normalized = new BsonDocument();
            foreach (var element in document)
                normalized.Add(element.Name, NormalizeIdForFingerprint(element.Value));
            return normalized;
        }

        if (value is BsonArray array)
        {
            var normalized = new BsonArray();
            foreach (var item in array)
                normalized.Add(NormalizeIdForFingerprint(item));
            return normalized;
        }

        return value;
    }

    internal static async Task<ExportManifest> ReadExportManifestAsync(IMongoDatabaseExportFileAccess files, string manifestPath, CancellationToken cancellationToken)
    {
        var json = await files.ReadAllTextAsync(manifestPath, cancellationToken).ConfigureAwait(false);
        var manifest = JsonSerializer.Deserialize<ExportManifest>(json, ManifestJsonOptions)
            ?? throw new ArgumentException("O manifesto da exportação está vazio ou inválido.", nameof(manifestPath));

        if (manifest.FormatVersion is < 1 or > CurrentFormatVersion
            || string.IsNullOrWhiteSpace(manifest.Database)
            || manifest.Collections is null
            || (manifest.FormatVersion >= 2 && manifest.Views is null)
            || (manifest.FormatVersion == 1 && manifest.Views is { Count: > 0 }))
        {
            throw new ArgumentException("O manifesto não pertence a um formato de exportação compatível.", nameof(manifestPath));
        }

        if (manifest.DocumentsPerCollectionLimit is < 1 or > 1_000_000
            || manifest.Collections.Any(collection => string.IsNullOrWhiteSpace(collection.Name)
                || string.IsNullOrWhiteSpace(collection.File)
                || IsSystemNamespace(collection.Name)
                || collection.Documents < 0
                || collection.Documents > manifest.DocumentsPerCollectionLimit
                || (manifest.FormatVersion >= 3 && (collection.Sha256 is null || collection.Sha256.Length != 64 || collection.Sha256.Any(character => !Uri.IsHexDigit(character))))))
        {
            throw new ArgumentException("O manifesto contém uma coleção inválida.", nameof(manifestPath));
        }

        if (manifest.Collections.Any(collection => collection.Name.Contains('\0'))
            || manifest.Views?.Any(view => view.Name?.Contains('\0') == true
                || view.ViewOn?.Contains('\0') == true) == true)
        {
            throw new ArgumentException("O manifesto contém namespace inválido.", nameof(manifestPath));
        }

        if (manifest.Collections.GroupBy(collection => collection.Name, StringComparer.Ordinal).Any(group => group.Count() > 1)
            || manifest.Collections.GroupBy(collection => collection.File, StringComparer.Ordinal).Any(group => group.Count() > 1))
        {
            throw new ArgumentException("O manifesto contém nomes de coleção ou arquivos duplicados.", nameof(manifestPath));
        }

        if (manifest.FormatVersion >= 2
            && (manifest.Views!.Any(view => string.IsNullOrWhiteSpace(view.Name) || string.IsNullOrWhiteSpace(view.ViewOn)
                    || IsSystemNamespace(view.Name) || IsSystemNamespace(view.ViewOn))
                || manifest.Views!.GroupBy(view => view.Name, StringComparer.Ordinal).Any(group => group.Count() > 1)
                || manifest.Collections.Select(collection => collection.Name)
                    .Intersect(manifest.Views!.Select(view => view.Name), StringComparer.Ordinal).Any()))
        {
            throw new ArgumentException("O manifesto contém definições de view inválidas ou nomes repetidos.", nameof(manifestPath));
        }

        return manifest;
    }

    internal static async Task<IReadOnlyList<BsonDocument>> ReadExportDocumentsAsync(IMongoDatabaseExportFileAccess files, string sourceFile, CancellationToken cancellationToken)
    {
        try
        {
            var json = await files.ReadAllTextAsync(sourceFile, cancellationToken).ConfigureAwait(false);
            return ParseExportDocuments(json, sourceFile);
        }
        catch (FormatException exception)
        {
            throw new ArgumentException($"O arquivo {Path.GetFileName(sourceFile)} não contém Extended JSON válido: {exception.Message}", nameof(sourceFile), exception);
        }
    }

    internal static string GetSafeExportFilePath(IMongoDatabaseExportFileAccess files, string sourceDirectory, string manifestFile)
    {
        var fileName = Path.GetFileName(manifestFile);

        if (!string.Equals(fileName, manifestFile, StringComparison.Ordinal) || !fileName.EndsWith(".extended.json", StringComparison.Ordinal))
        {
            throw new ArgumentException("O manifesto contém um caminho de arquivo de coleção inválido.", nameof(manifestFile));
        }

        var path = Path.GetFullPath(fileName, sourceDirectory);
        var root = Path.TrimEndingDirectorySeparator(sourceDirectory) + Path.DirectorySeparatorChar;

        if (!path.StartsWith(root, StringComparison.Ordinal) || !files.FileExists(path))
        {
            throw new FileNotFoundException("O arquivo de coleção declarado no manifesto não existe.", path);
        }

        return path;
    }

    private static int EnsureBsonDocumentSize(BsonDocument document, string sourceFile)
    {
        var bytes = document.ToBson().Length;
        if (bytes > MaximumBsonDocumentBytes)
            throw new ArgumentException(
                $"O arquivo {Path.GetFileName(sourceFile)} contém documento BSON acima do limite seguro de 16 MiB.",
                nameof(sourceFile));
        return bytes;
    }

    private static BsonDocument[] ParseExportDocuments(string json, string sourceFile)
    {
        var array = BsonSerializer.Deserialize<BsonArray>(IdentifierRepresentationService.RewriteConstructors(json));
        if (array.Any(value => !value.IsBsonDocument))
            throw new ArgumentException($"O arquivo {Path.GetFileName(sourceFile)} contém um item que não é documento BSON.", nameof(sourceFile));
        return array.Select(value => value.AsBsonDocument).ToArray();
    }

}
