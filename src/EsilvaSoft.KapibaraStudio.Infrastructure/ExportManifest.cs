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

internal sealed record ExportManifest(
    int FormatVersion,
    string Database,
    DateTimeOffset CreatedAtUtc,
    int DocumentsPerCollectionLimit,
    IReadOnlyList<ExportCollection> Collections,
    IReadOnlyList<ExportView>? Views = null)
{
    public ExportMetadata? Metadata { get; init; }
    public DatabaseDefinitionManifest? Definitions { get; init; }
}
