using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LiteDbAgentAuditTestWorkspace : IDisposable
{
    private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KapibaraStudio.AgentAuditTests", Guid.NewGuid().ToString("N"));
    public LiteDbAgentAuditTestWorkspace() => Directory.CreateDirectory(_directory);
    public string Path => System.IO.Path.Combine(_directory, "workspace.db");
    public LiteDatabase OpenOffline() => new($"Filename={Path};Connection=direct");
    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
