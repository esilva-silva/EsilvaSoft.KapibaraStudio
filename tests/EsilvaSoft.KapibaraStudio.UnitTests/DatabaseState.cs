using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class DatabaseState
{
    public HashSet<string> Collections { get; } = new(StringComparer.Ordinal);
    public List<BsonDocument> Definitions { get; } = [];
    public Dictionary<string, IReadOnlyList<BsonDocument>> Documents { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> WrittenDocuments { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, List<BsonDocument>> WrittenBsonDocuments { get; } = new(StringComparer.Ordinal);
    public List<bool> UpsertFlags { get; } = [];
    public List<int> BulkWriteBatchDocumentCounts { get; } = [];
    public List<int> BulkWriteBatchBytes { get; } = [];
    public List<string> WriteModelTypes { get; } = [];
    public bool FailDuplicateInsert { get; set; }
    public string? FailBulkWriteCollection { get; set; }
    public bool FailCreateAfterAdding { get; set; }
    public List<string> FindCalls { get; } = [];
    public List<string> Operations { get; } = [];
    public List<CreatedView> Views { get; } = [];
    public bool FailViewCreation { get; set; }
    public bool FailExportRead { get; set; }
    public bool FailCleanup { get; set; }
    public CancellationTokenSource? CancelAfterCreate { get; set; }

    public static DatabaseState WithSourceData()
    {
        var state = new DatabaseState();
        state.Collections.UnionWith(["movies", "active_movies", "system.views"]);
        state.Documents["movies"] = [new BsonDocument("_id", 1).Add("active", true).Add("title", "Movie")];
        state.Documents["system.views"] = [new BsonDocument("_id", "source.system.views")];
        state.Definitions.Add(new BsonDocument { { "name", "movies" }, { "type", "collection" } });
        state.Definitions.Add(new BsonDocument { { "name", "system.views" }, { "type", "collection" } });
        state.Definitions.Add(new BsonDocument
        {
            { "name", "active_movies" },
            { "type", "view" },
            { "options", new BsonDocument
                {
                    { "viewOn", "movies" },
                    { "pipeline", new BsonArray { new BsonDocument("$match", new BsonDocument("active", true)) } },
                    { "collation", new BsonDocument { { "locale", "en" }, { "strength", 2 } } }
                }
            }
        });
        return state;
    }
}
