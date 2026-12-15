using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;
using static EsilvaSoft.KapibaraStudio.Infrastructure.MongoDatabasePackageFormat;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal static class MongoDatabaseExporter
{
    private const int CurrentMetadataVersion = 2;
    private const string ManifestProducer = "EsilvaSoft.KapibaraStudio";
    private const string MongoSourceKind = "MongoDB";
    private const int ExportProgressDocumentInterval = 100;
    private static readonly string[] OmittedNamespacePatterns = ["system.*"];
    private static readonly JsonWriterSettings CanonicalJson = new() { OutputMode = JsonOutputMode.CanonicalExtendedJson };

    public static async Task<DatabaseExportResult> ExportDatabaseAsync(MongoOperationContext context, IMongoDatabaseExportFileAccess files, DatabaseExportRequest request, IReadOnlyList<string> collectionNames, CancellationToken cancellationToken)
    {
        request.Validate();
        var database = context.CreateClient().GetDatabase(request.Database);
        var sourceServerVersion = await ReadSourceServerVersionAsync(database, cancellationToken).ConfigureAwait(false);
        var serverMetadata = await ReadSourceTopologyAndFcvAsync(context.CreateClient().GetDatabase("admin"), cancellationToken).ConfigureAwait(false);
        var (collectionsToExport, views, definitionSnapshots, omittedSystemNamespaceCount) =
            await ReadExportDefinitionsAsync(database, collectionNames, cancellationToken).ConfigureAwait(false);
        var exportDirectory = CreateExportDirectory(files, request.Database);
        var collections = new List<ExportCollection>(collectionsToExport.Count);
        long totalDocuments = 0;
        var isTruncated = false;
        var settings = new JsonWriterSettings { OutputMode = JsonOutputMode.CanonicalExtendedJson, Indent = true };

        try
        {
            ReportExportProgress(request, DatabaseExportStage.Exporting, 0, collectionsToExport.Count, null, 0, 0);
            for (var index = 0; index < collectionsToExport.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var collectionName = collectionsToExport[index];
                var fileName = $"collection-{index + 1:D3}.extended.json";
                var filePath = Path.Combine(exportDirectory, fileName);
                var collection = database.GetCollection<BsonDocument>(collectionName);
                var count = 0;
                var collectionTruncated = false;

                string sha256;
                await using (var stream = files.CreateNewFile(filePath))
                using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                using (var hashingStream = new HashingWriteStream(stream, hash))
                await using (var writer = new StreamWriter(hashingStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true))
                using (var cursor = await collection.FindAsync(FilterDefinition<BsonDocument>.Empty, new FindOptions<BsonDocument> { Limit = request.DocumentsPerCollectionLimit + 1 }, cancellationToken).ConfigureAwait(false))
                {
                    await writer.WriteLineAsync("[").ConfigureAwait(false);
                    var first = true;

                    while (!collectionTruncated && await cursor.MoveNextAsync(cancellationToken).ConfigureAwait(false))
                    {
                        foreach (var document in cursor.Current)
                        {
                            if (count == request.DocumentsPerCollectionLimit)
                            {
                                collectionTruncated = true;
                                break;
                            }

                            if (!first)
                            {
                                await writer.WriteLineAsync(",").ConfigureAwait(false);
                            }

                            await writer.WriteAsync(document.ToJson(settings)).ConfigureAwait(false);
                            first = false;
                            count++;
                            if (count % ExportProgressDocumentInterval == 0)
                                ReportExportProgress(request, DatabaseExportStage.Exporting, index, collectionsToExport.Count,
                                    collectionName, count, totalDocuments + count);
                        }
                    }

                    await writer.WriteLineAsync().ConfigureAwait(false);
                    await writer.WriteLineAsync("]").ConfigureAwait(false);
                    await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
                    sha256 = Convert.ToHexStringLower(hash.GetHashAndReset());
                }

                collections.Add(new ExportCollection(collectionName, fileName, count, collectionTruncated, sha256));
                totalDocuments += count;
                isTruncated |= collectionTruncated;
                ReportExportProgress(request, DatabaseExportStage.Exporting, index + 1, collectionsToExport.Count,
                    index + 1 < collectionsToExport.Count ? collectionsToExport[index + 1] : null, 0, totalDocuments);
            }

            var manifest = new ExportManifest(
                CurrentFormatVersion,
                request.Database,
                DateTimeOffset.UtcNow,
                request.DocumentsPerCollectionLimit,
                collections,
                views)
            {
                Metadata = new ExportMetadata(
                    CurrentMetadataVersion,
                    ManifestProducer,
                    MongoSourceKind,
                    new ExportOmissions(OmittedNamespacePatterns, omittedSystemNamespaceCount))
                {
                    ServerVersion = sourceServerVersion,
                    Topology = serverMetadata.Topology,
                    FeatureCompatibilityVersion = serverMetadata.FeatureCompatibilityVersion
                },
                Definitions = definitionSnapshots
            };
            var manifestPath = Path.Combine(exportDirectory, "manifest.json");
            await files.WriteAllTextAsync(
                manifestPath,
                JsonSerializer.Serialize(manifest, ManifestJsonOptions),
                cancellationToken).ConfigureAwait(false);
            if (files is IExportDirectoryCommitAccess commitAccess)
                commitAccess.MarkExportDirectoryCommitted(exportDirectory);
        }
        catch (Exception exportException) when (files is IExportDirectoryCleanupAccess)
        {
            try
            {
                ((IExportDirectoryCleanupAccess)files).DeleteExportDirectory(exportDirectory);
            }
            catch (Exception cleanupException)
            {
                throw new IOException("A exportação falhou e os arquivos parciais não puderam ser removidos.",
                    new AggregateException(exportException, cleanupException));
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exportException).Throw();
            throw;
        }

        ReportExportProgress(request, DatabaseExportStage.Completed, collectionsToExport.Count,
            collectionsToExport.Count, null, 0, totalDocuments);

        return new DatabaseExportResult(exportDirectory, collections.Count + views.Count, totalDocuments, isTruncated);
    }

    private static void ReportExportProgress(DatabaseExportRequest request, DatabaseExportStage stage,
        int completedCollections, int totalCollections, string? currentCollection,
        int currentCollectionDocuments, long totalDocuments) =>
        request.Progress?.Report(new DatabaseExportProgress(stage, completedCollections, totalCollections,
            currentCollection, currentCollectionDocuments, totalDocuments));

    private static async Task<ExportServerVersion> ReadSourceServerVersionAsync(
        IMongoDatabase database,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await database.RunCommandAsync<BsonDocument>(
                new BsonDocument("buildInfo", 1), cancellationToken: cancellationToken).ConfigureAwait(false);
            if (response.TryGetValue("version", out var version) && version.IsString && !string.IsNullOrWhiteSpace(version.AsString))
                return new ExportServerVersion("Available", version.AsString);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // Version capture is best effort: never copy raw driver errors or server identity into the package.
        }

        return new ExportServerVersion("Unavailable", null);
    }

    private static async Task<(ExportServerTopology Topology, ExportFeatureCompatibilityVersion FeatureCompatibilityVersion)>
        ReadSourceTopologyAndFcvAsync(IMongoDatabase adminDatabase, CancellationToken cancellationToken)
    {
        var topology = new ExportServerTopology("Unavailable", "Unknown");
        var featureCompatibilityVersion = new ExportFeatureCompatibilityVersion("Unavailable", null);
        try
        {
            var hello = await adminDatabase.RunCommandAsync<BsonDocument>(
                new BsonDocument("hello", 1), cancellationToken: cancellationToken).ConfigureAwait(false);
            var kind = hello.TryGetValue("msg", out var message) && message.IsString
                && string.Equals(message.AsString, "isdbgrid", StringComparison.Ordinal)
                    ? "Mongos"
                    : hello.TryGetValue("setName", out var setName) && setName.IsString
                        && !string.IsNullOrWhiteSpace(setName.AsString)
                            ? "ReplicaSet"
                            : hello.Contains("isWritablePrimary") || hello.Contains("ismaster")
                                ? "Standalone"
                                : "Unknown";
            topology = new ExportServerTopology(kind == "Unknown" ? "Unknown" : "Available", kind);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // Topology is best effort; never serialize a raw server error or identity.
        }

        try
        {
            var response = await adminDatabase.RunCommandAsync<BsonDocument>(
                new BsonDocument { { "getParameter", 1 }, { "featureCompatibilityVersion", 1 } },
                cancellationToken: cancellationToken).ConfigureAwait(false);
            if (response.TryGetValue("featureCompatibilityVersion", out var value)
                && value.IsBsonDocument
                && value.AsBsonDocument.TryGetValue("version", out var version)
                && version.IsString
                && !string.IsNullOrWhiteSpace(version.AsString))
                featureCompatibilityVersion = new ExportFeatureCompatibilityVersion("Available", version.AsString);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // FCV may be unavailable due to permissions/version; keep a sanitized status only.
        }

        return (topology, featureCompatibilityVersion);
    }

    private static async Task<(List<string> Collections, List<ExportView> Views, DatabaseDefinitionManifest Definitions, int OmittedSystemNamespaceCount)> ReadExportDefinitionsAsync(
        IMongoDatabase database,
        IReadOnlyList<string> collectionNames,
        CancellationToken cancellationToken)
    {
        var definitions = new Dictionary<string, BsonDocument>(StringComparer.Ordinal);
        using var cursor = await database.ListCollectionsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        while (await cursor.MoveNextAsync(cancellationToken).ConfigureAwait(false))
        {
            foreach (var definition in cursor.Current)
            {
                if (definition.TryGetValue("name", out var nameValue) && nameValue.IsString)
                    definitions[nameValue.AsString] = definition;
            }
        }

        var views = new List<ExportView>();
        foreach (var definition in definitions.Values)
        {
            var name = definition["name"].AsString;
            if (!definition.TryGetValue("type", out var typeValue) || !typeValue.IsString || typeValue.AsString != "view")
                continue;

            if (IsSystemNamespace(name))
                continue;
            if (!definition.TryGetValue("options", out var optionsValue) || !optionsValue.IsBsonDocument)
                throw new InvalidOperationException($"A definição da view {name} não contém opções válidas.");

            var options = optionsValue.AsBsonDocument;
            if (!options.TryGetValue("viewOn", out var viewOnValue) || !viewOnValue.IsString
                || !options.TryGetValue("pipeline", out var pipelineValue) || !pipelineValue.IsBsonArray
                || pipelineValue.AsBsonArray.Any(stage => !stage.IsBsonDocument))
            {
                throw new InvalidOperationException($"A definição da view {name} não contém origem e pipeline válidos.");
            }

            var pipeline = pipelineValue.AsBsonArray.Select(stage => stage.AsBsonDocument.ToJson(CanonicalJson)).ToArray();
            var collation = options.TryGetValue("collation", out var collationValue) && collationValue.IsBsonDocument
                ? collationValue.AsBsonDocument.ToJson(CanonicalJson)
                : null;
            views.Add(new ExportView(name, viewOnValue.AsString, pipeline, collation));
        }

        var physicalNames = collectionNames.Where(name => !IsSystemNamespace(name)).Distinct(StringComparer.Ordinal).ToList();
        foreach (var name in physicalNames)
        {
            if (!definitions.TryGetValue(name, out var definition) || !definition.TryGetValue("type", out var type) || !type.IsString)
                throw new InvalidOperationException($"Não foi possível confirmar o tipo da namespace {name}; a exportação foi interrompida para evitar tratar uma view como coleção.");
        }

        var collections = physicalNames
            .Where(name => definitions[name]["type"].AsString != "view")
            .ToList();
        var collectionSnapshots = new List<CollectionDefinitionSnapshot>(collections.Count);
        foreach (var collectionName in collections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var definition = definitions[collectionName];
            if (!definition.TryGetValue("options", out var collectionOptionsValue))
            {
                collectionOptionsValue = new BsonDocument();
            }

            if (!collectionOptionsValue.IsBsonDocument)
            {
                throw new InvalidOperationException($"As opções da coleção {collectionName} não puderam ser lidas como documento; a exportação foi interrompida.");
            }

            var sourceOptions = collectionOptionsValue.AsBsonDocument;
            CollectionValidationInfo? validation = null;
            if (sourceOptions.Contains("validator") || sourceOptions.Contains("validationLevel") || sourceOptions.Contains("validationAction"))
            {
                var validator = sourceOptions.GetValue("validator", new BsonDocument());
                if (!validator.IsBsonDocument)
                {
                    throw new InvalidOperationException($"O validador da coleção {collectionName} não pôde ser lido como documento; a exportação foi interrompida.");
                }

                validation = new CollectionValidationInfo(
                    validator.AsBsonDocument.ToJson(CanonicalJson),
                    ParseExportValidationLevel(sourceOptions.GetValue("validationLevel", "strict"), collectionName),
                    ParseExportValidationAction(sourceOptions.GetValue("validationAction", "error"), collectionName));
            }

            var portableOptions = sourceOptions.DeepClone().AsBsonDocument;
            portableOptions.Remove("validator");
            portableOptions.Remove("validationLevel");
            portableOptions.Remove("validationAction");
            var indexes = await ReadExportIndexesAsync(database, collectionName, cancellationToken).ConfigureAwait(false);
            collectionSnapshots.Add(new CollectionDefinitionSnapshot(
                collectionName,
                portableOptions.ToJson(CanonicalJson),
                validation,
                indexes));
        }

        var viewSnapshots = views.Select(view => new ViewDefinitionSnapshot(
            view.Name,
            view.ViewOn,
            $"[{string.Join(",", view.Pipeline)}]",
            view.Collation)).ToList();
        var definitionSnapshots = new DatabaseDefinitionManifest(
            DatabaseDefinitionManifest.CurrentSchemaVersion,
            collectionSnapshots,
            viewSnapshots).Validate();
        var omittedSystemNamespaceCount = collectionNames.Concat(definitions.Keys)
            .Distinct(StringComparer.Ordinal)
            .Count(IsSystemNamespace);
        return (collections, views.OrderBy(view => view.Name, StringComparer.Ordinal).ToList(), definitionSnapshots, omittedSystemNamespaceCount);
    }

    private static async Task<IReadOnlyList<IndexDefinitionSnapshot>> ReadExportIndexesAsync(
        IMongoDatabase database,
        string collection,
        CancellationToken cancellationToken)
    {
        try
        {
            using var cursor = await database.GetCollection<BsonDocument>(collection).Indexes.ListAsync(cancellationToken).ConfigureAwait(false);
            var result = new List<IndexDefinitionSnapshot>();
            while (await cursor.MoveNextAsync(cancellationToken).ConfigureAwait(false))
            {
                foreach (var index in cursor.Current)
                {
                    if (index.TryGetValue("ready", out var ready) && ready.IsBoolean && !ready.AsBoolean)
                    {
                        throw new InvalidOperationException($"A coleção {collection} possui um índice ainda não pronto; a exportação de metadados foi interrompida.");
                    }

                    if (!index.TryGetValue("name", out var nameValue) || !nameValue.IsString
                        || !index.TryGetValue("key", out var keysValue) || !keysValue.IsBsonDocument)
                    {
                        throw new InvalidOperationException($"Uma definição de índice da coleção {collection} está incompleta; a exportação de metadados foi interrompida.");
                    }

                    var options = index.DeepClone().AsBsonDocument;
                    foreach (var generatedField in GeneratedIndexFields)
                    {
                        options.Remove(generatedField);
                    }

                    result.Add(new IndexDefinitionSnapshot(
                        nameValue.AsString,
                        keysValue.AsBsonDocument.ToJson(CanonicalJson),
                        options.ToJson(CanonicalJson)));
                }
            }

            return result;
        }
        catch (MongoCommandException exception) when (exception.Code == 13)
        {
            throw new UnauthorizedAccessException(
                $"Permissão insuficiente para capturar índices da coleção {collection}; a exportação foi interrompida sem gerar o pacote.",
                exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new UnauthorizedAccessException(
                $"Permissão insuficiente para capturar índices da coleção {collection}; a exportação foi interrompida sem gerar o pacote.",
                exception);
        }
        catch (MongoException exception)
        {
            throw new InvalidOperationException(
                $"Não foi possível capturar todos os índices da coleção {collection}; a exportação foi interrompida sem gerar o pacote.",
                exception);
        }
    }

    private static CollectionValidationLevel ParseExportValidationLevel(BsonValue value, string collection)
    {
        if (!value.IsString)
        {
            throw new InvalidOperationException($"O nível de validação da coleção {collection} não é compatível; a exportação foi interrompida.");
        }

        return value.AsString.ToLowerInvariant() switch
        {
            "off" => CollectionValidationLevel.Off,
            "strict" => CollectionValidationLevel.Strict,
            "moderate" => CollectionValidationLevel.Moderate,
            _ => throw new InvalidOperationException($"O nível de validação da coleção {collection} não é suportado; a exportação foi interrompida.")
        };
    }

    private static CollectionValidationAction ParseExportValidationAction(BsonValue value, string collection)
    {
        if (!value.IsString)
        {
            throw new InvalidOperationException($"A ação de validação da coleção {collection} não é compatível; a exportação foi interrompida.");
        }

        return value.AsString.ToLowerInvariant() switch
        {
            "error" => CollectionValidationAction.Error,
            "warn" => CollectionValidationAction.Warn,
            _ => throw new InvalidOperationException($"A ação de validação da coleção {collection} não é suportada; a exportação foi interrompida.")
        };
    }

    private static string CreateExportDirectory(IMongoDatabaseExportFileAccess files, string database)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        var safeDatabase = string.Concat(database.Select(character =>
            character is '/' or '\\' or ':' || invalidCharacters.Contains(character) ? '_' : character));
        var name = $"{safeDatabase}-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}";
        return files.CreateExportDirectory(name);
    }
}
