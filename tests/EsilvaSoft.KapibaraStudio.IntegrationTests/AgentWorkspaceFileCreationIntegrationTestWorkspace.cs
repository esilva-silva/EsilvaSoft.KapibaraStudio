using System.Text;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;
internal sealed class AgentWorkspaceFileCreationIntegrationTestWorkspace : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "KapibaraStudio.Tests", "create-file-" + Guid.NewGuid().ToString("N"));
    public AgentWorkspaceFileCreationIntegrationTestWorkspace() => Directory.CreateDirectory(Root);
    public void Dispose() => Directory.Delete(Root, true);
}
