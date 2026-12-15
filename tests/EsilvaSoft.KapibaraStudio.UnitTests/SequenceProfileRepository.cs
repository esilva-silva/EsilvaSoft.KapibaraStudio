using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SequenceProfileRepository(
    IReadOnlyList<ConnectionProfile> initial,
    IReadOnlyList<ConnectionProfile> final) : IConnectionProfileRepository
{
    public int GetAllCalls { get; private set; }
    public Func<CancellationToken, Task<IReadOnlyList<ConnectionProfile>>>? InitialReadHandler { get; init; }
    public Func<CancellationToken, Task<IReadOnlyList<ConnectionProfile>>>? FinalReadHandler { get; init; }

    public Task<IReadOnlyList<ConnectionProfile>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        GetAllCalls++;
        if (GetAllCalls == 1) return InitialReadHandler?.Invoke(cancellationToken) ?? Task.FromResult(initial);
        return FinalReadHandler?.Invoke(cancellationToken) ?? Task.FromResult(final);
    }

    public Task SaveAsync(ConnectionProfile profile, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task DeleteAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
