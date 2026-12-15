using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspacePipelineInputSchemas(IMetadataCache metadata)
{
    // Merged pipeline input schema per scope, memoized so PipelineInputSchema always returns a stable reference
    // while the sampled schema and the declared validator underneath it stay the same (CompletionContextCache
    // compares CollectionSchema by reference; a fresh instance on every call would defeat that cache).
    private readonly Dictionary<(ConnectionIdentity Connection, string Database, string Collection), (CollectionSchema? Sampled, CollectionSchema? Validator, CollectionSchema? Merged)> _pipelineInputSchemas = [];
    private readonly object _pipelineInputSchemaGate = new();

    /// <summary>Reads the pipeline input shape without I/O; used only while typing (<see cref="MetadataAccess.Peek"/>).</summary>
    internal CollectionSchema? Resolve(CatalogScope scope)
    {
        if (scope.Database.Length == 0 || scope.Collection.Length == 0) return null;
        var sampled = metadata.GetSampledSchema(scope.Connection, scope.Database, scope.Collection, MetadataAccess.Peek).Value;
        var validator = metadata.GetDefinition(scope.Connection, scope.Database, scope.Collection, MetadataAccess.Peek).Value?.Validator;
        if (sampled is null) return validator;
        if (validator is null) return sampled;
        var key = (scope.Connection, scope.Database, scope.Collection);
        lock (_pipelineInputSchemaGate)
        {
            if (_pipelineInputSchemas.TryGetValue(key, out var cached) && ReferenceEquals(cached.Sampled, sampled) && ReferenceEquals(cached.Validator, validator))
                return cached.Merged;
            var merged = CollectionSchema.Merge([sampled, validator]);
            _pipelineInputSchemas[key] = (sampled, validator, merged);
            return merged;
        }
    }
}
