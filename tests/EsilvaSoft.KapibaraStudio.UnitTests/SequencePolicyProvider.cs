using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SequencePolicyProvider : IAgentAuthorizationPolicyProvider
{
    private readonly AgentAuthorizationPolicySnapshot?[] _snapshots;
    private readonly bool _throws;
    private int _index;

    public SequencePolicyProvider(params AgentAuthorizationPolicySnapshot?[] snapshots) => _snapshots = snapshots;

    public SequencePolicyProvider(bool throws)
    {
        _snapshots = [];
        _throws = throws;
    }

    public Task<AgentAuthorizationPolicySnapshot?> LoadAsync(Guid principalId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_throws) throw new InvalidOperationException("private policy store detail");
        var index = Interlocked.Increment(ref _index) - 1;
        return Task.FromResult(_snapshots[Math.Min(index, _snapshots.Length - 1)]);
    }
}
