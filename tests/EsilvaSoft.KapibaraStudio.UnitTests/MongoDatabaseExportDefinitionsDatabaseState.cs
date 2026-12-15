using System.Reflection;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoDatabaseExportDefinitionsDatabaseState
{
    public static MongoDatabaseExportDefinitionsDatabaseState Create(string serverVersion) => new(serverVersion);

    private MongoDatabaseExportDefinitionsDatabaseState(string serverVersion) => ServerVersion = serverVersion;

    public List<string> CollectionNames { get; } = ["items", "active_items"];
    public List<BsonDocument> Definitions { get; } =
    [
        new BsonDocument
        {
            { "name", "items" }, { "type", "collection" },
            { "options", new BsonDocument
                {
                    { "capped", true }, { "size", 8192 },
                    { "validator", new BsonDocument("$jsonSchema", new BsonDocument("bsonType", "object")) },
                    { "validationLevel", "strict" }, { "validationAction", "warn" }
                }
            }
        },
        new BsonDocument
        {
            { "name", "active_items" }, { "type", "view" },
            { "options", new BsonDocument
                {
                    { "viewOn", "items" },
                    { "pipeline", new BsonArray { new BsonDocument("$match", new BsonDocument("active", true)) } },
                    { "collation", new BsonDocument("locale", "en") }
                }
            }
        }
    ];
    public List<BsonDocument> Indexes { get; } =
    [
        new BsonDocument { { "v", 2 }, { "key", new BsonDocument("_id", 1) }, { "name", "_id_" }, { "ns", "source.items" } },
        new BsonDocument { { "v", 2 }, { "key", new BsonDocument("title", 1) }, { "name", "title_1" }, { "unique", true }, { "ns", "source.items" } }
    ];
    public List<string> FindCalls { get; } = [];
    public bool FailIndexRead { get; set; }
    public bool FailBuildInfo { get; set; }
    public bool FailHello { get; set; }
    public bool FailFcv { get; set; }
    public BsonDocument HelloResponse { get; set; } = new("isWritablePrimary", true);
        public string ServerVersion { get; set; }
    public string FeatureCompatibilityVersion { get; set; } = "8.0";
}
