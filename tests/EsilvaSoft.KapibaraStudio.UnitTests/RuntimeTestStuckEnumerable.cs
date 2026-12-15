using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeTestStuckEnumerable(Task release) : IAsyncEnumerable<AgentProviderEvent>, IAsyncEnumerator<AgentProviderEvent>
{
    private bool _read;

    public AgentProviderEvent Current => new(AgentEventKind.MessageStarted);

    public IAsyncEnumerator<AgentProviderEvent> GetAsyncEnumerator(CancellationToken cancellationToken = default) => this;

    public ValueTask<bool> MoveNextAsync()
    {
        if (_read)
        {
            return ValueTask.FromResult(false);
        }

        _read = true;
        return ValueTask.FromResult(true);
    }

    public async ValueTask DisposeAsync() => await release;
}
