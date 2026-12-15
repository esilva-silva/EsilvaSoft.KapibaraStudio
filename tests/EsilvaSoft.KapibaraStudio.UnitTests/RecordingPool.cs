using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;
internal sealed class RecordingPool : IMongoClientPool
{
    public ConcurrentQueue<(string User, string Host)> Requests { get; } = new();
    public IMongoClient GetClient(MongoClientSettings settings)
    {
        Requests.Enqueue((settings.Credential.Username, settings.Server.Host));
        throw new ClientRequestedException(); // Stops before any driver/network operation.
    }
}
