using System.Text.Json;
using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using MongoDB.Bson;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The v1 metadata reads a kapibara-tools-v2 call is made of (get_workspace_context, list_databases, list_collections,
/// get_cached_schema, get_indexes, get_search_indexes), answered over a kapi-sim domain as the handlers answer after their
/// gates: the same response records and serializers, the cached schema through the product's own schema inference
/// (<see cref="SchemaBuilder"/> over a $sample-shaped projection) and <see cref="AgentToolCachedSchemaReader.Sampled"/>.
/// The connection is synthetic; a call for another connection, or for a collection the domain does not have, is refused
/// like the handlers refuse a target outside the turn's scope. No MongoDB, grant or user data is involved.
/// </summary>
internal sealed class ToolFormatMetadata(KapiSimDomain domain, string? collection, bool activeFile = true)
{
    /// <summary>
    /// Another authorized database of the synthetic connection, with only names: one collection per month from 2006 to 2025
    /// (240), more than one page of list_collections, so list_names has to follow <c>next</c>.
    /// </summary>
    internal const string OtherDatabase = "kapi_sim_legado";

    internal static readonly IReadOnlyList<string> OtherCollections =
        [.. Enumerable.Range(0, 240).Select(month => FormattableString.Invariant($"eventos_{2006 + month / 12}_{month % 12 + 1:00}"))];

    /// <summary>The page size of the list handlers.</summary>
    internal const int NamesPage = 200;

    internal const string ConnectionName = "kapi-sim";
    internal const string ActiveFileName = "consulta.js";

    /// <summary>Same seed as the captured executions of the dataset: one synthetic connection.</summary>
    internal static readonly Guid ConnectionId = ToolFormatDataset.Id("kapi-sim-connection");

    private static readonly DateTimeOffset SampledAt = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The $sample projection of the product: key names and $type, four levels, five elements of each array.</summary>
    private const int SampleDepth = 4;
    private const int SampleElements = 5;

    public KapiSimDomain Domain { get; } = domain;

    /// <summary>Collection of the tab; null for a tab without a target (a new, unconnected editor).</summary>
    public string? Collection { get; } = collection;

    /// <summary>The synthetic workspace of the file examples (package 5); null for the metadata examples.</summary>
    public ToolFormatWorkspace? Workspace { get; init; }

    /// <summary>
    /// The tab as the Studio captures it: the synthetic connection, the domain database and the collection, and with a
    /// workspace its folder and the tab's unsaved text (document version 1, as the turn request).
    /// </summary>
    public AgentWorkspaceContext? Tab => Collection is null ? null : new(SampledAt, ActiveFileName: activeFile ? ActiveFileName : null,
        TabId: "kapi-sim-tab", ConnectionId: ConnectionId.ToString("D"), ConnectionName: ConnectionName, DatabaseName: Domain.Database,
        CollectionName: Collection)
    {
        WorkspaceFolder = Workspace is null ? null : FolderPath,
        DocumentVersion = Workspace?.Buffer is null ? null : 1,
        BufferText = Workspace?.Buffer,
    };

    /// <summary>A folder name only: the prompt shows its last segment, and no handler touches a disk here.</summary>
    internal const string FolderPath = "C:/kapi-sim/workspace";

    public AgentToolResult Answer(AgentTurnId turn, AgentToolCallId call, string tool, string? argumentsJson)
    {
        var arguments = argumentsJson is null ? null : JsonNode.Parse(argumentsJson) as JsonObject;
        if (arguments is null) return Failed(turn, call, AgentToolValidation.InvalidArguments);
        if (ToolFormatWorkspace.Handles(tool))
            return Workspace?.Answer(turn, call, tool, arguments) ?? Failed(turn, call, AgentToolValidation.PermissionDenied);
        if (tool == GetWorkspaceContext)
        {
            var tab = Collection is null ? null : new WorkspaceTab(ConnectionId.ToString("D"), ConnectionName, Domain.Database, Collection, true);
            var file = activeFile ? new WorkspaceActiveFile(ActiveFileName, null, false, false) : null;
            return Succeeded(turn, call, JsonSerializer.Serialize(new WorkspaceContextResponse(null, file, tab), AgentToolValidation.SessionSerializerOptions));
        }
        if (Text(arguments, "connectionId") != ConnectionId.ToString("D")) return Failed(turn, call, AgentToolValidation.PermissionDenied);
        var database = Text(arguments, "database");
        var skip = arguments["skip"] is JsonValue value && value.TryGetValue<int>(out var offset) ? offset : 0;
        switch (tool)
        {
            case ListDatabases:
                return Names(turn, call, [Domain.Database, OtherDatabase], skip);
            case ListCollections:
                return database is null ? Failed(turn, call, AgentToolValidation.InvalidArguments)
                    : Names(turn, call, database == Domain.Database ? [.. Domain.Collections.Select(item => item.Name)]
                        : database == OtherDatabase ? OtherCollections : [], skip);
        }
        if (database != Domain.Database || Domain.Collections.FirstOrDefault(item => item.Name == Text(arguments, "collection")) is not { } target)
            return tool == GetCachedSchema
                ? Succeeded(turn, call, AgentToolCachedSchemaReader.Json(CachedSchemaResponse.None("NoCachedSchema")))
                : Failed(turn, call, AgentToolValidation.PermissionDenied);
        return tool switch
        {
            GetCachedSchema => Succeeded(turn, call, AgentToolCachedSchemaReader.Json(AgentToolCachedSchemaReader.Sampled(Schema(target), SampledAt, fresh: true))),
            GetIndexes => Succeeded(turn, call, JsonSerializer.Serialize(new IndexesResponse(Indexes(target), false, null), AgentToolValidation.SerializerOptions)),
            GetSearchIndexes => Succeeded(turn, call, """{"indexes":[],"truncated":false}"""),
            _ => Failed(turn, call, AgentToolValidation.InvalidArguments),
        };
    }

    /// <summary>The schema the metadata cache would hold after sampling every document of the collection.</summary>
    internal static CollectionSchema Schema(KapiSimCollection collection) =>
        new SchemaBuilder().AddSample([.. collection.Documents.Select(document => new SampledDocument(Fields(BsonDocument.Parse(document.GetRawText()), SampleDepth)))])
            .Build();

    private static List<AgentMongoIndexSummary> Indexes(KapiSimCollection collection)
    {
        var indexes = new List<AgentMongoIndexSummary> { new("_id_", ["_id"], false, false, false) { KeyDirections = ["1"] } };
        foreach (var index in collection.Indexes)
        {
            var keys = index.Keys.EnumerateObject().ToList();
            indexes.Add(new(index.Name, [.. keys.Select(key => key.Name)], index.Unique, false, false)
            {
                KeyDirections = [.. keys.Select(key => key.Value.ValueKind == JsonValueKind.Number ? key.Value.GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture) : key.Value.GetString()!)],
            });
        }
        return indexes;
    }

    // What MongoMetadataSource.ParseSample reads from the $sample projection: name, $type alias, children and the first elements.
    private static SampledField[] Fields(BsonDocument document, int depth) =>
        [.. document.Elements.Select(element => Field(element.Name, element.Value, depth))];

    private static SampledField Field(string name, BsonValue value, int depth) => new(name, TypeAlias(value),
        depth > 1 && value is BsonDocument child ? Fields(child, depth - 1) : [],
        depth > 1 && value is BsonArray array
            ? [.. array.Take(SampleElements).Select(item => new SampledElement(TypeAlias(item), item is BsonDocument nested ? Fields(nested, depth - 1) : []))]
            : []);

    /// <summary>The <c>$type</c> alias MongoDB returns for a value.</summary>
    internal static string TypeAlias(BsonValue value) => value.BsonType switch
    {
        BsonType.Double => "double",
        BsonType.String => "string",
        BsonType.Document => "object",
        BsonType.Array => "array",
        BsonType.Binary => "binData",
        BsonType.ObjectId => "objectId",
        BsonType.Boolean => "bool",
        BsonType.DateTime => "date",
        BsonType.Null => "null",
        BsonType.RegularExpression => "regex",
        BsonType.Int32 => "int",
        BsonType.Timestamp => "timestamp",
        BsonType.Int64 => "long",
        BsonType.Decimal128 => "decimal",
        BsonType.MinKey => "minKey",
        BsonType.MaxKey => "maxKey",
        _ => "unknown",
    };

    private static AgentToolResult Names(AgentTurnId turn, AgentToolCallId call, IEnumerable<string> names, int skip)
    {
        var sorted = names.Order(StringComparer.Ordinal).ToList();
        var page = sorted.Skip(skip).Take(NamesPage).ToArray();
        return Succeeded(turn, call, JsonSerializer.Serialize(new NamesResponse(page, sorted.Count > skip + page.Length), AgentToolValidation.SerializerOptions));
    }

    private static string? Text(JsonObject arguments, string key) =>
        arguments[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static AgentToolResult Succeeded(AgentTurnId turn, AgentToolCallId call, string data) =>
        new(default, turn, call, AgentToolResultStatus.Succeeded, data);

    private static AgentToolResult Failed(AgentTurnId turn, AgentToolCallId call, string code) =>
        new(default, turn, call, AgentToolResultStatus.Failed, ErrorCode: code);
}
