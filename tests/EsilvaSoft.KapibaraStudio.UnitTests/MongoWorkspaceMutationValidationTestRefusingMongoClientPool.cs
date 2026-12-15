using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoWorkspaceMutationValidationTestRefusingMongoClientPool : IMongoClientPool
{
    public int Requests { get; private set; }

    public IMongoClient GetClient(MongoClientSettings settings)
    {
        Requests++;
        throw new AssertionException("O teste de validação não pode solicitar um cliente MongoDB.");
    }
}
