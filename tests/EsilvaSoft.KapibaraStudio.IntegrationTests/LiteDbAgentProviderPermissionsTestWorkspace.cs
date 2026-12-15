using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LiteDbAgentProviderPermissionsTestWorkspace : IDisposable
{
    private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KapibaraStudio.Tests", Guid.NewGuid().ToString("N"));
    public string Path => System.IO.Path.Combine(_directory, "workspace.db");
    public LiteDatabase OpenOffline()
    {
        Directory.CreateDirectory(_directory);
        return new($"Filename={Path};Connection=direct");
    }
    public void Dispose()
    {
        if (Directory.Exists(_directory)) LiteDbTeardownDiagnostics.DeleteDirectory(_directory);
    }
}
