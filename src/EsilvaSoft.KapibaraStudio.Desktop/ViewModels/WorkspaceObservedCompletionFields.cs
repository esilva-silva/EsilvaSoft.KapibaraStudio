using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceObservedCompletionFields
{
    // Inferred fields per collection, valid while the result sets, profile, connection and database stay the same.
    private (StructuredResultSet[] Sets, ConnectionProfile? Profile, string Connection, string Database, Dictionary<string, IReadOnlyList<string>> Fields)? _observedFields;

    internal IReadOnlyList<string> Get(StructuredResultSet[] sets, ConnectionProfile? profile, string connection, string database, string collection)
    {
        // Results only change on execution or destination change: reuse the inference instead of parsing documents per keystroke.
        if (_observedFields is not { } memo || !ReferenceEquals(memo.Sets, sets) || memo.Profile != profile
            || memo.Connection != connection || memo.Database != database)
            _observedFields = memo = (sets, profile, connection, database, new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal));
        if (memo.Fields.TryGetValue(collection, out var cached)) return cached;
        var documents = sets.Where(set => set.Origin.Profile?.Name == connection && set.Origin.Database == database &&
                set.Origin.Collection == collection && (connection != profile?.Name || set.Origin.Profile == profile))
            .SelectMany(set => set.Documents ?? []).Take(8).Select(document => document.Json).Where(json => json.Length <= 65536);
        return memo.Fields[collection] = MqlAutocompleteService.InferFieldPaths(documents).Take(128).ToArray();
    }
}
