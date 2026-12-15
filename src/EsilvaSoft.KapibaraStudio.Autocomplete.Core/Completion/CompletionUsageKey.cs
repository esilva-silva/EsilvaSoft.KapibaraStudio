using System.Collections.Concurrent;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;


/// <summary>Privacy-safe identity used to scope a completion-use signal.</summary>
public sealed record CompletionUsageKey
{
    public CompletionUsageKey(string connectionId, string database, string collection, string shape, string symbolId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(collection);
        ArgumentException.ThrowIfNullOrWhiteSpace(shape);
        ArgumentException.ThrowIfNullOrWhiteSpace(symbolId);
        ConnectionId = connectionId;
        Database = database;
        Collection = collection;
        Shape = shape;
        SymbolId = symbolId;
    }

    public string ConnectionId { get; }
    public string Database { get; }
    public string Collection { get; }
    public string Shape { get; }
    public string SymbolId { get; }
}
