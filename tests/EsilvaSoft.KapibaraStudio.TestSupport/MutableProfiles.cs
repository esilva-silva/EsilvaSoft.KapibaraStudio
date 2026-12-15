using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class MutableProfiles(ConnectionProfile profile) : IConnectionProfileRepository
{
    private volatile ConnectionProfile _profile = profile;

    public ConnectionProfile Profile
    {
        get => _profile;
        set => _profile = value;
    }

    public Task<IReadOnlyList<ConnectionProfile>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ConnectionProfile>>([_profile]);

    public Task SaveAsync(ConnectionProfile profile, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task DeleteAsync(Guid profileId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
