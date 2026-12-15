using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeListener : IAgentBrokerServerInstance
{
    public Stream Stream { get; } = new MemoryStream();
    public TaskCompletionSource WaitStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int DisposeCalls { get; private set; }
    public async Task WaitForConnectionAsync(CancellationToken cancellationToken)
    {
        WaitStarted.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
    }
    public ValueTask DisposeAsync()
    {
        DisposeCalls++;
        return Stream.DisposeAsync();
    }
}
