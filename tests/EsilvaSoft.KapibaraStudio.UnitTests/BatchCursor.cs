using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class BatchCursor(IReadOnlyList<IReadOnlyList<string>> batches) : IAsyncCursor<string>
{
    private int _index = -1;
    private IReadOnlyList<string> _current = [];
    public int BatchesRead { get; private set; }
    public int ItemsObserved { get; private set; }
    public IEnumerable<string> Current => Counted();
    private IEnumerable<string> Counted()
    {
        foreach (var item in _current)
        {
            ItemsObserved++;
            yield return item;
        }
    }
    public bool MoveNext(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (++_index >= batches.Count) return false;
        _current = batches[_index];
        BatchesRead++;
        return true;
    }
    public Task<bool> MoveNextAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(MoveNext(cancellationToken));
    public void Dispose() { }
}
