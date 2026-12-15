using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using LiteDB;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class LiteDbAgentAuditRetentionTestWorkspace : IDisposable
{
    private readonly string _directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KapibaraStudio.AgentAuditRetention", Guid.NewGuid().ToString("N"));
    public LiteDbAgentAuditRetentionTestWorkspace() => Directory.CreateDirectory(_directory);
    public string Path => System.IO.Path.Combine(_directory, "workspace.db");
    public LiteDatabase OpenOffline() => new($"Filename={Path};Connection=direct");
    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
