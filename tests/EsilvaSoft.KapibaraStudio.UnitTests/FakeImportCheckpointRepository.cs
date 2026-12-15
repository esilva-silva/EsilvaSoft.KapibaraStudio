using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeImportCheckpointRepository : IImportCheckpointRepository
{
    public ImportCheckpoint? Created { get; private set; }
    public List<ImportCheckpoint> Updates { get; } = [];
    public List<string> Events { get; } = [];
    public List<ImportCheckpoint> Pending { get; } = [];
    public bool FailCreate { get; set; }
    public Task<IReadOnlyList<ImportCheckpoint>> GetPendingAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ImportCheckpoint>>(Pending.ToArray());
    public Task CreateAsync(ImportCheckpoint checkpoint, CancellationToken cancellationToken = default)
    {
        if (FailCreate) throw new InvalidOperationException("Synthetic checkpoint persistence failure.");
        Created = checkpoint;
        Pending.Add(checkpoint);
        Events.Add("create");
        return Task.CompletedTask;
    }
    public Task UpdateAsync(ImportCheckpoint checkpoint, CancellationToken cancellationToken = default)
    {
        Updates.Add(checkpoint);
        Pending[0] = checkpoint;
        Events.Add("update");
        return Task.CompletedTask;
    }
    public Task ResetForRestartAsync(ImportCheckpoint expected, ImportCheckpoint restarted,
        CancellationToken cancellationToken = default)
    {
        var index = Pending.FindIndex(checkpoint => checkpoint.Id == expected.Id);
        if (index < 0 || Pending[index] != expected)
            throw new InvalidOperationException("Synthetic stale checkpoint.");
        Pending[index] = restarted;
        Events.Add("reset");
        return Task.CompletedTask;
    }
    public Task CompleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Pending.RemoveAll(checkpoint => checkpoint.Id == id);
        Events.Add("complete");
        return Task.CompletedTask;
    }
}
