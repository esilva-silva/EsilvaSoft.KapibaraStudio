using System.Buffers;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed record PreparedCollectionDefinition(
    CollectionDefinitionSnapshot Snapshot,
    BsonDocument Options,
    BsonDocument? CreateCommand,
    string OptionsItemId,
    string? ValidatorItemId,
    IReadOnlyList<PreparedIndexDefinition> Indexes)
{
    public string ActiveCreateItemId => OptionsItemId;
}
