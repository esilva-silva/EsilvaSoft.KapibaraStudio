using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class StubProfileRepository(IReadOnlyList<ConnectionProfile>? profiles = null, bool returnNull = false) : IConnectionProfileRepository
{
    public int GetAllCalls { get; private set; }
    public IReadOnlyList<ConnectionProfile> Profiles { get; } = profiles ?? [];
    public Func<CancellationToken, Task<IReadOnlyList<ConnectionProfile>>>? GetAllHandler { get; init; }

    public Task<IReadOnlyList<ConnectionProfile>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        GetAllCalls++;
        if (GetAllHandler is { } handler) return handler(cancellationToken);
        if (returnNull) return Task.FromResult<IReadOnlyList<ConnectionProfile>>(null!);
        return Task.FromResult(Profiles);
    }

    public Task SaveAsync(ConnectionProfile profile, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task DeleteAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
