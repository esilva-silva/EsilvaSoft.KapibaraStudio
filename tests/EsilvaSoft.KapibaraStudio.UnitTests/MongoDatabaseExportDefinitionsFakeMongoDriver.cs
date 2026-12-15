using System.Reflection;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoDatabaseExportDefinitionsFakeMongoDriver(MongoDatabaseExportDefinitionsDatabaseState state)
{
    public IMongoClient Client { get; } = CreateProxy<IMongoClient>((method, args) => method.Name switch
    {
        "GetDatabase" => CreateDatabase(state),
        _ => throw new NotSupportedException(method.Name)
    });

    private static IMongoDatabase CreateDatabase(MongoDatabaseExportDefinitionsDatabaseState state) => CreateProxy<IMongoDatabase>((method, args) => method.Name switch
    {
        "ListCollectionNamesAsync" => Task.FromResult(CreateCursor(state.CollectionNames)),
        "ListCollectionsAsync" => Task.FromResult(CreateCursor(state.Definitions)),
        "RunCommandAsync" => ReadCommand(state, GetCommandDocument(args![0]!)),
        "GetCollection" => CreateCollection(state, (string)args![0]!),
        _ => throw new NotSupportedException(method.Name)
    });

    private static BsonDocument GetCommandDocument(object command) => command switch
    {
        BsonDocument document => document,
        Command<BsonDocument> typedCommand => typedCommand.Render(BsonSerializer.SerializerRegistry).Document,
        _ => throw new NotSupportedException($"Unexpected command wrapper: {command.GetType().Name}.")
    };

    private static Task<BsonDocument> ReadCommand(MongoDatabaseExportDefinitionsDatabaseState state, BsonDocument command)
    {
        if (command.Contains("buildInfo"))
        {
            if (state.FailBuildInfo)
                throw new UnauthorizedAccessException("Synthetic buildInfo error containing private-secret.");
            return Task.FromResult(new BsonDocument("version", state.ServerVersion));
        }
        if (command.Contains("hello"))
        {
            if (state.FailHello)
                throw new UnauthorizedAccessException("Synthetic hello error containing private-host.example.");
            return Task.FromResult(state.HelloResponse);
        }
        if (command.Contains("getParameter"))
        {
            if (state.FailFcv)
                throw new UnauthorizedAccessException("Synthetic getParameter error containing private-secret.");
            return Task.FromResult(new BsonDocument("featureCompatibilityVersion", new BsonDocument("version", state.FeatureCompatibilityVersion)));
        }
        throw new NotSupportedException("Synthetic command is outside this test surface.");
    }

    private static IMongoCollection<BsonDocument> CreateCollection(MongoDatabaseExportDefinitionsDatabaseState state, string name) =>
        CreateProxy<IMongoCollection<BsonDocument>>((method, args) =>
        {
            if (method.Name == "get_Indexes")
            {
                return CreateIndexManager(state);
            }

            if (method.Name == "FindAsync")
            {
                state.FindCalls.Add(name);
                return Task.FromResult(CreateCursor(Array.Empty<BsonDocument>()));
            }

            throw new NotSupportedException(method.Name);
        });

    private static IMongoIndexManager<BsonDocument> CreateIndexManager(MongoDatabaseExportDefinitionsDatabaseState state) =>
        CreateProxy<IMongoIndexManager<BsonDocument>>((method, _) =>
        {
            if (method.Name != "ListAsync")
            {
                throw new NotSupportedException(method.Name);
            }

            if (state.FailIndexRead)
            {
                throw new UnauthorizedAccessException("Synthetic permission failure.");
            }

            return Task.FromResult(CreateCursor(state.Indexes));
        });

    private static IAsyncCursor<T> CreateCursor<T>(IReadOnlyList<T> items)
    {
        var moved = false;
        return CreateProxy<IAsyncCursor<T>>((method, _) => method.Name switch
        {
            "MoveNext" or "MoveNextAsync" => MoveNext(method.Name == "MoveNextAsync"),
            "get_Current" => moved ? items : Array.Empty<T>(),
            "Dispose" => null,
            _ => throw new NotSupportedException(method.Name)
        });

        object MoveNext(bool async) {
            if (moved || items.Count == 0)
            {
                return async ? Task.FromResult(false) : false;
            }

            moved = true;
            return async ? Task.FromResult(true) : true;
        }
    }

    private static T CreateProxy<T>(Func<MethodInfo, object?[], object?> handler) where T : class
    {
        var proxy = DispatchProxy.Create<T, MongoDatabaseExportDefinitionsDispatchProxy<T>>();
        ((MongoDatabaseExportDefinitionsDispatchProxy<T>)(object)proxy).Handler = handler;
        return proxy;
    }
}
