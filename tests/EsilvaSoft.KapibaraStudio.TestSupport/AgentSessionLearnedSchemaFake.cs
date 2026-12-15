using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentSessionLearnedSchemaFake : ILearnedSchemaRepository
{
    public LearnedSchemaHydrationResult Result { get; set; } = new(LearnedSchemaHydrationState.NotLearned, null, null);
    public Func<LearnedSchemaKey, CancellationToken, Task<LearnedSchemaHydrationResult>>? ReadAvailability { get; set; }
    public int ReadAvailabilityCalls { get; private set; }
    public Task<LearnedSchemaSnapshot?> GetAsync(LearnedSchemaKey key, CancellationToken cancellationToken) =>
        Task.FromResult(Result.Snapshot);
    public Task<LearnedSchemaHydrationResult> ReadAvailabilityAsync(LearnedSchemaKey key, CancellationToken cancellationToken)
    {
        ReadAvailabilityCalls++;
        return ReadAvailability is { } read ? read(key, cancellationToken) : Task.FromResult(Result);
    }
    public Task<IReadOnlyList<LearnedSchemaKey>> ListKeysAsync(Guid profileId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<SchemaCommitResult> ApplyAsync(SchemaObservationDelta delta, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<bool> WasBatchCommittedAsync(LearnedSchemaKey key, Guid batchId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task RenameAsync(LearnedSchemaKey source, LearnedSchemaKey destination, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<int> RemoveAsync(LearnedSchemaKey key, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<int> RemoveDatabaseAsync(Guid profileId, string database, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<int> RemoveProfileAsync(Guid profileId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
