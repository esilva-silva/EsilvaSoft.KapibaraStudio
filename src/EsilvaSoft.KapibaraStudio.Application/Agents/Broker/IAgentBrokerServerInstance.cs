namespace EsilvaSoft.KapibaraStudio.Application.Agents.Broker;


/// <summary>A listening transport instance whose connected stream is owned by its broker connection.</summary>
public interface IAgentBrokerServerInstance : IAsyncDisposable
{
    Stream Stream { get; }
    Task WaitForConnectionAsync(CancellationToken cancellationToken);
}
