using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceTabExecutionRequest(
    ConnectionProfile profile, string mode, MongoQuery query, bool historyEnabled, UuidDisplayPolicy uuidPolicy)
{
    internal ConnectionProfile Profile { get; } = profile;
    internal MongoQuery Query { get; } = query;
    internal UuidDisplayPolicy UuidPolicy { get; } = uuidPolicy;
    internal bool SaveQueryHistory { get; } = mode == "Consulta JSON" && historyEnabled;
    internal ConsoleRequest? Console { get; } = mode == "Console"
        ? new(profile, query.Database, query.FilterJson, Math.Clamp(query.Limit, 1, 1000),
            Math.Clamp(query.MaxTimeMs ?? 30000, 1, 300000), historyEnabled)
        : null;

    internal static MongoQuery NormalizeQuery(MongoQuery query) => query with
    {
        ProjectionJson = EmptyToNull(query.ProjectionJson),
        SortJson = EmptyToNull(query.SortJson),
        HintJson = EmptyToNull(query.HintJson),
        Comment = EmptyToNull(query.Comment),
        CollationJson = EmptyToNull(query.CollationJson)
    };

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
