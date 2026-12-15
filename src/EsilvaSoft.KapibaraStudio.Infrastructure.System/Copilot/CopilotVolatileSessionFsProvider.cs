using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;
using Microsoft.Data.Sqlite;

#pragma warning disable GHCP001 // SessionFs is experimental in the pinned SDK; this isolated prototype validates its contract.

namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;


internal sealed class CopilotVolatileSessionFsProvider(CopilotVolatileSessionFsState state)
    : SessionFsProvider, ISessionFsSqliteProvider, ISessionFsSqliteTransactionProvider
{
    protected override Task<string> ReadFileAsync(string path, CancellationToken cancellationToken) => state.ReadFileAsync(path, cancellationToken);
    protected override Task WriteFileAsync(string path, string content, int? mode, CancellationToken cancellationToken) => state.WriteFileAsync(path, content, cancellationToken);
    protected override Task AppendFileAsync(string path, string content, int? mode, CancellationToken cancellationToken) => state.AppendFileAsync(path, content, cancellationToken);
    protected override Task<bool> ExistsAsync(string path, CancellationToken cancellationToken) => state.ExistsAsync(path, cancellationToken);
    protected override Task<SessionFsStatResult> StatAsync(string path, CancellationToken cancellationToken) => state.StatAsync(path, cancellationToken);
    protected override Task MakeDirectoryAsync(string path, bool recursive, int? mode, CancellationToken cancellationToken) => state.MakeDirectoryAsync(path, recursive, cancellationToken);
    protected override Task<IList<string>> ReadDirectoryAsync(string path, CancellationToken cancellationToken) => state.ReadDirectoryAsync(path, cancellationToken);
    protected override Task<IList<SessionFsReaddirWithTypesEntry>> ReadDirectoryWithTypesAsync(string path, CancellationToken cancellationToken) => state.ReadDirectoryWithTypesAsync(path, cancellationToken);
    protected override Task RemoveAsync(string path, bool recursive, bool force, CancellationToken cancellationToken) => state.RemoveAsync(path, recursive, force, cancellationToken);
    protected override Task RenameAsync(string source, string destination, CancellationToken cancellationToken) => state.RenameAsync(source, destination, cancellationToken);
    public Task<SessionFsSqliteResult?> QueryAsync(SessionFsSqliteQueryType queryType, string query, IDictionary<string, object?>? bindParams, CancellationToken cancellationToken) => state.QuerySqliteAsync(queryType, query, bindParams, cancellationToken);
    public Task<bool> ExistsAsync(CancellationToken cancellationToken) => state.SqliteExistsAsync(cancellationToken);
    public Task<IList<SessionFsSqliteResult>> TransactionAsync(IList<SessionFsSqliteStatement> statements, CancellationToken cancellationToken) => state.ExecuteTransactionAsync(statements, cancellationToken);
}

#pragma warning restore GHCP001
