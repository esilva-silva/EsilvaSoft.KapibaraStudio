using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class WorkspaceDocumentTools(WorkspaceService workspace)
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);

    internal async Task<string> InsertAsync(ConnectionProfile profile, string database, string collection,
        string json, CancellationToken cancellationToken)
    {
        var result = await workspace.InsertAsync(profile, database, collection, json, cancellationToken);
        return T("insertedDocument") + (result.InsertedId is null ? string.Empty : $" _id: {result.InsertedId}");
    }

    internal async Task<(string Preview, string Status)> PreviewAsync(ConnectionProfile profile, string database, string collection,
        string filter, CancellationToken cancellationToken)
    {
        var page = await workspace.QueryAsync(profile, new MongoQuery(database, collection, filter, Limit: 1), cancellationToken);
        var document = page.Documents.Count == 0
            ? T("previewNone")
            : page.Documents[0];
        var status = page.Documents.Count == 0
            ? T("previewNotFound")
            : T("previewLoaded");
        return (document, status);
    }

    internal async Task<string> InsertManyAsync(ConnectionProfile profile, string database, string collection,
        string json, decimal? maximum, bool ordered, CancellationToken cancellationToken)
    {
        var request = new BulkInsertRequest(database, collection, json, decimal.ToInt32(maximum ?? 1_000), ordered);
        var count = await workspace.InsertManyAsync(profile, request, cancellationToken);
        return F("bulkInsertDone", count);
    }

    internal async Task<string> ReplaceAsync(ConnectionProfile profile, string database, string collection,
        string filter, string json, CancellationToken cancellationToken)
    {
        var result = await workspace.ReplaceAsync(profile, database, collection, filter, json, cancellationToken);
        return F("replaceDone", result.MatchedCount, result.ModifiedCount);
    }

    internal async Task<string> UpdateAsync(ConnectionProfile profile, string database, string collection,
        string filter, string update, bool upsert, string arrayFilters, CancellationToken cancellationToken)
    {
        var request = new DocumentUpdateRequest(
            database,
            collection,
            filter,
            update,
            upsert,
            string.IsNullOrWhiteSpace(arrayFilters) ? null : arrayFilters);
        var result = await workspace.UpdateAsync(profile, request, cancellationToken);
        return F("partialUpdateDone", result.MatchedCount, result.ModifiedCount) +
            (result.InsertedId is null ? string.Empty : F("upsertedId", result.InsertedId));
    }

    internal async Task<(string Document, string Status)> FindAndModifyAsync(ConnectionProfile profile, string database, string collection,
        string filter, string update, bool upsert, string arrayFilters, CancellationToken cancellationToken)
    {
        var request = new DocumentUpdateRequest(database, collection, filter, update, upsert, string.IsNullOrWhiteSpace(arrayFilters) ? null : arrayFilters);
        var result = await workspace.FindAndModifyAsync(profile, request, cancellationToken);
        var document = result.DocumentJson ?? T("findModifyNone");
        var status = result.DocumentJson is null ? T("findModifyNone") : T("findModifyDone");
        return (document, status);
    }

    internal async Task<string> DeleteAsync(ConnectionProfile profile, string database, string collection,
        string filter, bool many, CancellationToken cancellationToken)
    {
        var result = many
            ? await workspace.DeleteManyAsync(profile, database, collection, filter, cancellationToken)
            : await workspace.DeleteAsync(profile, database, collection, filter, cancellationToken);
        return many ? F("deleteManyDone", result.MatchedCount) : F("deleteOneDone", result.MatchedCount);
    }
}
