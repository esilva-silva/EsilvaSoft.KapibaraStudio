using System.Buffers;
using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using static EsilvaSoft.KapibaraStudio.Infrastructure.MongoDatabaseExportImportService;
using static EsilvaSoft.KapibaraStudio.Infrastructure.MongoDatabasePackageFormat;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal static class MongoLogicalDatabaseImportPreview
{
    internal static async Task<DatabaseImportPreview> PreviewAsync(MongoOperationContext context,
        IMongoDatabaseExportFileAccess files, ConnectionProfile profile, DatabaseImportRequest request,
        CancellationToken cancellationToken)
    {
        request.Validate();
        var sourceDirectory = files.NormalizePath(request.SourceDirectory);
        if (!Path.IsPathFullyQualified(sourceDirectory))
            throw new InvalidOperationException("O adapter de arquivos precisa retornar uma pasta de origem absoluta.");
        var manifestPath = Path.Combine(sourceDirectory, "manifest.json");
        if (!files.DirectoryExists(sourceDirectory) || !files.FileExists(manifestPath))
            throw new ArgumentException("O pacote não contém um manifesto acessível.", nameof(request));
        var manifest = await ReadExportManifestAsync(files, manifestPath, cancellationToken).ConfigureAwait(false);
        if (request.DuplicatePolicy == DatabaseImportDuplicatePolicy.Reject
            && manifest.Collections.Sum(collection => (long)collection.Documents) > MaximumRejectPreflightDocuments)
            throw new ArgumentException("A política Rejeitar limita a pré-validação a 1.000.000 de documentos por pacote.", nameof(request));
        var definitionRestore = PrepareDefinitionRestore(request, manifest);
        var preparedCollections = new List<PreparedCollection>(manifest.Collections.Count);
        foreach (var sourceCollection in manifest.Collections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sourceFile = GetSafeExportFilePath(files, sourceDirectory, sourceCollection.File);
            var actualHash = await HashImportFileAsync(files, sourceFile, cancellationToken).ConfigureAwait(false);
            if (manifest.FormatVersion >= 3 && !string.Equals(actualHash, sourceCollection.Sha256, StringComparison.Ordinal))
                throw new ArgumentException($"O arquivo {Path.GetFileName(sourceFile)} não corresponde ao SHA-256 declarado no manifesto.", nameof(request));
            preparedCollections.Add(new PreparedCollection(sourceCollection, sourceFile, actualHash));
        }
        var preflight = new PreparedImport(sourceDirectory, manifest, definitionRestore,
            preparedCollections, PrepareViews(request.TargetDatabase, manifest));
        var database = context.CreateClient().GetDatabase(request.TargetDatabase);
        var destinationNamespaces = await GetTargetNamespacesAsync(database, cancellationToken).ConfigureAwait(false);
        return CreateImportPreview(profile, request, preflight, destinationNamespaces);
    }

    private static async Task<string> HashImportFileAsync(IMongoDatabaseExportFileAccess files, string path,
        CancellationToken cancellationToken)
    {
        await using var stream = await OpenImportReadStreamAsync(files, path, cancellationToken).ConfigureAwait(false);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        try
        {
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken).ConfigureAwait(false)) > 0)
                hash.AppendData(buffer, 0, read);
            return Convert.ToHexStringLower(hash.GetHashAndReset());
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static DatabaseImportPreview CreateImportPreview(ConnectionProfile profile,
        DatabaseImportRequest request, PreparedImport preflight, List<TargetNamespace> destinationNamespaces)
    {
        var existing = destinationNamespaces.Select(item => item.Name).ToHashSet(StringComparer.Ordinal);
        var nonSystem = destinationNamespaces.Where(item => !IsSystemNamespace(item.Name)).ToArray();
        var canUpsertIntoExisting = CanUpsertIntoExistingCollections(request,
            preflight.Collections, preflight.Views, nonSystem);
        var items = preflight.Collections.Select(item => new DatabaseImportPreviewItem(
                DatabaseImportObjectKind.Collection, item.Manifest.Name, item.Manifest.Documents,
                existing.Contains(item.Manifest.Name)))
            .Concat(preflight.Views.Select(item => new DatabaseImportPreviewItem(
                DatabaseImportObjectKind.View, item.Name, 0, existing.Contains(item.Name))))
            .ToArray();
        var destinationIsEmpty = nonSystem.Length == 0;
        var fingerprint = ComputeImportPreviewFingerprint(profile, request, preflight, destinationNamespaces);
        return new DatabaseImportPreview(request.TargetDatabase, request.DuplicatePolicy, request.RestoreDefinitions,
            items, destinationNamespaces.Select(item => item.Name).ToArray(), destinationIsEmpty,
            preflight.Collections.Sum(item => (long)item.Manifest.Documents), fingerprint, canUpsertIntoExisting);
    }
}
