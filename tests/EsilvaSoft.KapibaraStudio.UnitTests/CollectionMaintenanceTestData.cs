using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;


internal static class CollectionMaintenanceTestData
{
    public static CollectionMaintenancePreflight Preflight(string database = "catalogo", string collection = "clientes") =>
        new(database, collection,
            "{\"isWritablePrimary\":true}",
            "{\"type\":\"collection\",\"options\":{}}",
            "{\"count\":1,\"storageSize\":64}",
            new CollectionValidationInfo("{}", CollectionValidationLevel.Strict, CollectionValidationAction.Error),
            CollectionMaintenancePreflight.ExpectedSource,
            DateTimeOffset.UtcNow);
}
