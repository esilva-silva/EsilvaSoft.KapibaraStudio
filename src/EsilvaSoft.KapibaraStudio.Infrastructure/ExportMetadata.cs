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

internal sealed record ExportMetadata(
    int Version,
    string Producer,
    string SourceKind,
    ExportOmissions Omissions)
{
    public ExportServerVersion? ServerVersion { get; init; }
    public ExportServerTopology? Topology { get; init; }
    public ExportFeatureCompatibilityVersion? FeatureCompatibilityVersion { get; init; }
}
