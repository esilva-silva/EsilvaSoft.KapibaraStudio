using System.IO.Pipes;
using System.Security.Principal;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;

namespace EsilvaSoft.KapibaraStudio.SystemAdapters;

internal sealed class ServerInstance(NamedPipeServerStream pipe) : IAgentBrokerServerInstance
{
    public Stream Stream => pipe;
    public Task WaitForConnectionAsync(CancellationToken cancellationToken) => pipe.WaitForConnectionAsync(cancellationToken);
    public ValueTask DisposeAsync() => pipe.DisposeAsync();
}
