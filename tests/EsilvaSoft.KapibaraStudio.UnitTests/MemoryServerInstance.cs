using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryServerInstance : IAgentBrokerServerInstance
{
    public Stream Stream { get; } = new MemoryStream();
    public Task WaitForConnectionAsync(CancellationToken cancellationToken) => Task.Delay(Timeout.Infinite, cancellationToken);
    public ValueTask DisposeAsync()
    {
        Stream.Dispose();
        return ValueTask.CompletedTask;
    }
}
