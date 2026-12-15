using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoExportFilePortTestRefusingMongoClientPool : IMongoClientPool
{
    public IMongoClient GetClient(MongoClientSettings settings) =>
        throw new AssertionException("Import path validation must not request a MongoDB client.");
}
