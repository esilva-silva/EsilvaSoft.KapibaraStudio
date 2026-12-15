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

public class MongoDatabaseExportImportDispatchProxy<T> : DispatchProxy where T : class
{
    public Func<MethodInfo, object?[], object?> Handler { get; set; } = (_, _) => null;
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
        Handler(targetMethod ?? throw new InvalidOperationException("Missing target method."), args ?? []);
}
