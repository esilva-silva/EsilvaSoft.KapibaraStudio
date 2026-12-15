using System.Reflection;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoDatabaseExportDefinitionsFakeClientPool(MongoDatabaseExportDefinitionsFakeMongoDriver driver) : IMongoClientPool
{
    public IMongoClient GetClient(MongoClientSettings settings) => driver.Client;
}
