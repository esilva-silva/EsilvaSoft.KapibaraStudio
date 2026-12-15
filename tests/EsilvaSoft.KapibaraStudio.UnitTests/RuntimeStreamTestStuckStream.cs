using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RuntimeStreamTestStuckStream(Task<bool> never) : IAsyncEnumerable<AgentProviderEvent>, IAsyncEnumerator<AgentProviderEvent>
{
    public AgentProviderEvent Current => new(AgentEventKind.MessageStarted);

    public IAsyncEnumerator<AgentProviderEvent> GetAsyncEnumerator(CancellationToken cancellationToken = default) => this;

    public ValueTask<bool> MoveNextAsync() => new(never);

    public ValueTask DisposeAsync() => new(never);
}
