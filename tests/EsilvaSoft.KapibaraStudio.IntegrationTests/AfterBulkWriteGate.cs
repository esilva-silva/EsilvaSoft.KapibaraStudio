using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class AfterBulkWriteGate(IImportCheckpointRepository inner, string readyPath) : IImportCheckpointRepository
{
    public Task<IReadOnlyList<ImportCheckpoint>> GetPendingAsync(CancellationToken cancellationToken = default) =>
        inner.GetPendingAsync(cancellationToken);
    public Task CreateAsync(ImportCheckpoint checkpoint, CancellationToken cancellationToken = default) =>
        inner.CreateAsync(checkpoint, cancellationToken);
    public async Task UpdateAsync(ImportCheckpoint checkpoint, CancellationToken cancellationToken = default)
    {
        await File.WriteAllTextAsync(readyPath, checkpoint.Id.ToString("N"), cancellationToken);
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
    }
    public Task ResetForRestartAsync(ImportCheckpoint expected, ImportCheckpoint restarted, CancellationToken cancellationToken = default) =>
        inner.ResetForRestartAsync(expected, restarted, cancellationToken);
    public Task CompleteAsync(Guid id, CancellationToken cancellationToken = default) => inner.CompleteAsync(id, cancellationToken);
}
