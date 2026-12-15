using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class AdvancedAggregationTestRefusingMongoClientPool : IMongoClientPool
{
    public int Requests { get; private set; }

    public IMongoClient GetClient(MongoClientSettings settings)
    {
        Requests++;
        throw new AssertionException("Agregação recusada não pode solicitar um cliente MongoDB.");
    }
}
