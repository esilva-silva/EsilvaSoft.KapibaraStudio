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

internal sealed class MongoDatabaseExportImportFakeMongoDriver
{
    public Dictionary<string, DatabaseState> Databases { get; } = new(StringComparer.Ordinal);
    public int ClientRequests { get; set; }
    public IMongoClient Client { get; }

    public MongoDatabaseExportImportFakeMongoDriver()
    {
        Client = CreateProxy<IMongoClient>((method, args) => method.Name switch
        {
            "GetDatabase" => GetDatabase((string)args![0]!),
            _ => throw new NotSupportedException($"Unexpected IMongoClient method {method.Name}.")
        });
    }

    private IMongoDatabase GetDatabase(string name)
    {
        if (!Databases.TryGetValue(name, out var state)) Databases[name] = state = new DatabaseState();
        return CreateProxy<IMongoDatabase>((method, args) => method.Name switch
        {
            "ListCollectionNamesAsync" => Task.FromResult(CreateCursor(state.Collections.ToArray())),
            "ListCollectionsAsync" => Task.FromResult(CreateCursor(GetCollectionInfos(state))),
            "CreateCollectionAsync" => CreateCollection(state, (string)args![0]!),
            "DropCollectionAsync" => DropCollection(state, (string)args![0]!),
            "GetCollection" => GetCollection(state, (string)args![0]!),
            "CreateViewAsync" => CreateView(state, args!),
            _ => throw new NotSupportedException($"Unexpected IMongoDatabase method {method.Name}.")
        });
    }

    private static Task CreateCollection(DatabaseState state, string name)
    {
        state.Collections.Add(name);
        state.Operations.Add($"create:{name}");
        state.CancelAfterCreate?.Cancel();
        if (state.FailCreateAfterAdding) throw new InvalidOperationException("Synthetic uncertain create.");
        return Task.CompletedTask;
    }

    private static Task DropCollection(DatabaseState state, string name)
    {
        state.Operations.Add($"drop:{name}");
        if (state.FailCleanup) throw new InvalidOperationException("Synthetic cleanup failure.");
        state.Collections.Remove(name);
        return Task.CompletedTask;
    }

    private static IMongoCollection<BsonDocument> GetCollection(DatabaseState state, string name) =>
        CreateProxy<IMongoCollection<BsonDocument>>((method, args) =>
        {
            if (method.Name == "get_Indexes")
                return CreateProxy<IMongoIndexManager<BsonDocument>>((indexMethod, _) =>
                {
                    if (indexMethod.Name != "ListAsync") throw new NotSupportedException($"Unexpected IMongoIndexManager method {indexMethod.Name}.");
                    IReadOnlyList<BsonDocument> indexes = [new BsonDocument { { "v", 2 }, { "key", new BsonDocument("_id", 1) }, { "name", "_id_" }, { "ns", $"source.{name}" } }];
                    return Task.FromResult(CreateCursor(indexes));
                });
            if (method.Name == "FindAsync")
            {
                if (state.FailExportRead) throw new InvalidOperationException("Synthetic export read failure.");
                state.FindCalls.Add(name);
                return Task.FromResult(CreateCursor(state.Documents.TryGetValue(name, out var documents) ? documents : []));
            }
            if (method.Name == "BulkWriteAsync") return BulkWrite(state, name, args!);
            throw new NotSupportedException($"Unexpected IMongoCollection method {method.Name}.");
        });

    private static BsonDocument[] GetCollectionInfos(DatabaseState state)
    {
        var infos = state.Definitions.Select(document => document.DeepClone().AsBsonDocument).ToList();
        var known = infos.Select(document => document.GetValue("name", BsonNull.Value))
            .Where(value => value.BsonType == BsonType.String).Select(value => value.AsString)
            .ToHashSet(StringComparer.Ordinal);
        infos.AddRange(state.Collections.Where(name => !known.Contains(name))
            .Select(name => new BsonDocument("name", name).Add("type", "collection")));
        return infos.ToArray();
    }

    private static Task<BulkWriteResult<BsonDocument>> BulkWrite(DatabaseState state, string collection, object?[] args)
    {
        var writes = ((IEnumerable<WriteModel<BsonDocument>>)args[0]!).ToArray();
        if (string.Equals(state.FailBulkWriteCollection, collection, StringComparison.Ordinal))
            throw new InvalidOperationException("Synthetic bulk write failure.");
        state.WrittenDocuments[collection] = state.WrittenDocuments.GetValueOrDefault(collection) + writes.Length;
        var documents = writes.Select(model => model switch
        {
            InsertOneModel<BsonDocument> insert => insert.Document,
            ReplaceOneModel<BsonDocument> replace => replace.Replacement,
            _ => throw new NotSupportedException("Unexpected import write model.")
        }).ToArray();
        state.WriteModelTypes.AddRange(writes.Select(model => model.GetType().Name));
        state.UpsertFlags.AddRange(writes.Select(model => model is ReplaceOneModel<BsonDocument> replace && replace.IsUpsert));
        if (state.FailDuplicateInsert && writes.Any(model => model is InsertOneModel<BsonDocument>))
            throw new InvalidOperationException("Synthetic duplicate key collision.");
        if (!state.WrittenBsonDocuments.TryGetValue(collection, out var capturedDocuments))
            state.WrittenBsonDocuments[collection] = capturedDocuments = [];
        capturedDocuments.AddRange(documents);
        var storedDocuments = state.Documents.TryGetValue(collection, out var existingDocuments)
            ? existingDocuments.ToList() : [];
        foreach (var model in writes)
        {
            if (model is InsertOneModel<BsonDocument> insert)
            {
                storedDocuments.Add(insert.Document);
                continue;
            }

            if (model is ReplaceOneModel<BsonDocument> replace)
            {
                var id = replace.Replacement["_id"];
                var existingIndex = storedDocuments.FindIndex(document => document.TryGetValue("_id", out var existingId)
                    && existingId == id);
                if (existingIndex >= 0) storedDocuments[existingIndex] = replace.Replacement;
                else if (replace.IsUpsert) storedDocuments.Add(replace.Replacement);
            }
        }
        state.Documents[collection] = storedDocuments;
        state.BulkWriteBatchDocumentCounts.Add(writes.Length);
        state.BulkWriteBatchBytes.Add(documents.Sum(document => document.ToBson().Length));
        state.Operations.Add($"write:{collection}");
        var insertedCount = writes.Count(model => model is InsertOneModel<BsonDocument>);
        return Task.FromResult<BulkWriteResult<BsonDocument>>(new BulkWriteResult<BsonDocument>.Acknowledged(
            writes.Length, 0, 0, insertedCount, insertedCount, writes, Array.Empty<BulkWriteUpsert>()));
    }

    private static Task CreateView(DatabaseState state, object?[] args)
    {
        if (state.FailViewCreation) throw new InvalidOperationException("Synthetic view creation failure.");
        var name = (string)args[0]!;
        var viewOn = (string)args[1]!;
        var pipeline = (PipelineDefinition<BsonDocument, BsonDocument>)args[2]!;
        var options = args[3] as CreateViewOptions<BsonDocument>;
        state.Collections.Add(name);
        state.Views.Add(new CreatedView(
            name,
            viewOn,
            pipeline.ToString(BsonSerializer.SerializerRegistry.GetSerializer<BsonDocument>(), BsonSerializer.SerializerRegistry),
            options?.Collation));
        state.Definitions.Add(new BsonDocument("name", name).Add("type", "view").Add("options", new BsonDocument
        {
            { "viewOn", viewOn },
            { "pipeline", BsonSerializer.Deserialize<BsonArray>(pipeline.ToString(BsonSerializer.SerializerRegistry.GetSerializer<BsonDocument>(), BsonSerializer.SerializerRegistry)) },
            { "collation", options?.Collation is null ? BsonNull.Value : options.Collation.ToBsonDocument() }
        }));
        state.Operations.Add($"view:{name}");
        return Task.CompletedTask;
    }

    private static IAsyncCursor<T> CreateCursor<T>(IReadOnlyList<T> items)
    {
        var moved = false;
        return CreateProxy<IAsyncCursor<T>>((method, _) => method.Name switch
        {
            "MoveNext" => Move(),
            "MoveNextAsync" => Task.FromResult(Move()),
            "get_Current" => moved ? items : Array.Empty<T>(),
            "Dispose" => null,
            _ => throw new NotSupportedException($"Unexpected IAsyncCursor method {method.Name}.")
        });

        bool Move()
        {
            if (moved || items.Count == 0) return false;
            moved = true;
            return true;
        }
    }

    private static T CreateProxy<T>(Func<MethodInfo, object?[], object?> handler) where T : class
    {
        var proxy = DispatchProxy.Create<T, MongoDatabaseExportImportDispatchProxy<T>>();
        ((MongoDatabaseExportImportDispatchProxy<T>)(object)proxy).Handler = handler;
        return proxy;
    }
}
