using System.Reflection;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MongoDatabaseExportDefinitionsMemoryExportFilesCommitStream(Action<byte[]> commit) : MemoryStream
{
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            commit(ToArray());
        }

        base.Dispose(disposing);
    }
}
