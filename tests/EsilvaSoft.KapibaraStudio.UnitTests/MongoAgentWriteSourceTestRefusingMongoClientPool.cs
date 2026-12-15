using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoAgentWriteSourceTestRefusingMongoClientPool : IMongoClientPool
{
    public int Requests { get; private set; }

    public IMongoClient GetClient(MongoClientSettings settings)
    {
        Requests++;
        throw new AssertionException("Cliente MongoDB solicitado por teste de recusa anterior ao envio.");
    }
}
