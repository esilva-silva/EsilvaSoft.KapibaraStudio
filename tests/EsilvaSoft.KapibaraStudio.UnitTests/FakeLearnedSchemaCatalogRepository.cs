using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;


/// <summary>
/// In-memory <see cref="ILearnedSchemaRepository"/> for <see cref="LearnedSchemaCatalogSourceTests"/>: exercises
/// only the L15 read path (<see cref="ReadAvailabilityAsync"/>), with per-key call counting for the LRU and
/// zero-I/O opt-out assertions. Every write member is unused by this source and throws if ever called.
/// </summary>
internal sealed class FakeLearnedSchemaCatalogRepository : ILearnedSchemaRepository
{
    private readonly Dictionary<LearnedSchemaKey, int> _callsByKey = [];
    private int _readAvailabilityCalls;

    public Func<LearnedSchemaKey, LearnedSchemaHydrationResult>? OnRead { get; set; }

    public int ReadAvailabilityCalls => Volatile.Read(ref _readAvailabilityCalls);

    public int CallsFor(LearnedSchemaKey key)
    {
        lock (_callsByKey) return _callsByKey.GetValueOrDefault(key);
    }

    public Task<LearnedSchemaHydrationResult> ReadAvailabilityAsync(LearnedSchemaKey key, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _readAvailabilityCalls);
        lock (_callsByKey) _callsByKey[key] = _callsByKey.GetValueOrDefault(key) + 1;
        var result = OnRead?.Invoke(key) ?? new LearnedSchemaHydrationResult(LearnedSchemaHydrationState.NotLearned, null, null);
        return Task.FromResult(result);
    }

    public Task<LearnedSchemaSnapshot?> GetAsync(LearnedSchemaKey key, CancellationToken cancellationToken) =>
        throw new NotSupportedException("O catálogo aprendido usa apenas ReadAvailabilityAsync.");

    public Task<IReadOnlyList<LearnedSchemaKey>> ListKeysAsync(Guid profileId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<SchemaCommitResult> ApplyAsync(SchemaObservationDelta delta, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> WasBatchCommittedAsync(LearnedSchemaKey key, Guid batchId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task RenameAsync(LearnedSchemaKey source, LearnedSchemaKey destination, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<int> RemoveAsync(LearnedSchemaKey key, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<int> RemoveDatabaseAsync(Guid profileId, string database, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<int> RemoveProfileAsync(Guid profileId, CancellationToken cancellationToken) => throw new NotSupportedException();
}
