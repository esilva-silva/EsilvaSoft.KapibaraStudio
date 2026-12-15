using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Acesso compartilhado pelas facetas. Só a fachada abre e descarta o banco.</summary>
internal sealed class LiteDbWorkspaceAccess(LiteDatabase database, object gate, Action throwIfDisposed)
{
    internal object Gate => gate;

    internal void ThrowIfDisposed() => throwIfDisposed();

    internal ILiteCollection<T> GetCollection<T>(string name) => database.GetCollection<T>(name);

    internal ILiteCollection<BsonDocument> GetCollection(string name) => database.GetCollection(name);

    internal IEnumerable<string> GetCollectionNames() => database.GetCollectionNames();

    internal Task RunAsync(Action action, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ThrowIfDisposed();
                action();
            }
        }, cancellationToken);

    internal Task<T> RunAsync<T>(Func<T> action, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (gate)
            {
                ThrowIfDisposed();
                return action();
            }
        }, cancellationToken);

    /// <summary>Runs a short local write inside one LiteDB transaction; no network await ever happens inside it.</summary>
    internal void InTransaction(Action action)
    {
        var owned = database.BeginTrans();
        try
        {
            action();
            if (owned) database.Commit();
        }
        catch
        {
            if (owned) database.Rollback();
            throw;
        }
    }
}
