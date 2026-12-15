using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;
internal sealed class AgentWorkspaceFilePickerTestCatalog : IAgentWorkspaceFileCatalog
{
    public int Calls { get; private set; }
    public Func<string, IReadOnlyList<string>, CancellationToken, Task<AgentWorkspaceFileListing>> Handler { get; set; } =
        static (_, _, _) => Task.FromResult(new AgentWorkspaceFileListing([], false));
    public Task<AgentWorkspaceFileListing> ListAsync(string root, IReadOnlyList<string> exclusions,
        int maximumListed, int maximumVisited, CancellationToken cancellationToken)
    {
        Calls++;
        Assert.That(maximumListed, Is.EqualTo(1000));
        Assert.That(maximumVisited, Is.EqualTo(20000));
        return Handler(root, exclusions, cancellationToken);
    }
}
