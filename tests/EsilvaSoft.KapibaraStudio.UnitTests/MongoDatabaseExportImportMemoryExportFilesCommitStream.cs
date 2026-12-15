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

internal sealed class MongoDatabaseExportImportMemoryExportFilesCommitStream(Action<string> commit) : MemoryStream
{
    protected override void Dispose(bool disposing)
    {
        if (disposing) commit(Encoding.UTF8.GetString(ToArray()));
        base.Dispose(disposing);
    }
}
