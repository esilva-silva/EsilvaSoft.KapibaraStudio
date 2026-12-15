using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class LinkIntroducedDuringRead(MemoryAgentFiles files) : IAgentBoundedFileReader, IAgentWorkspacePathProbe
{
    private volatile bool _linkInstalled;
    public TaskCompletionSource ReadEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource ReleaseRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool ExternalFixtureWasRead { get; private set; }

    public AgentFileReadResult Read(string fullPath, int maximumBytes) => files.Read(fullPath, maximumBytes);

    public async Task<AgentFileReadResult> ReadAsync(string fullPath, int maximumBytes, CancellationToken cancellationToken)
    {
        ReadEntered.TrySetResult();
        await ReleaseRead.Task.WaitAsync(cancellationToken);
        if (_linkInstalled)
        {
            ExternalFixtureWasRead = true;
            return new AgentFileReadResult(AgentFileReadState.Read, Encoding.UTF8.GetBytes("outside secret fixture\n"));
        }

        return await files.ReadAsync(fullPath, maximumBytes, cancellationToken);
    }

    public void InstallLink() => _linkInstalled = true;

    public bool DirectoryExists(string fullPath) => files.DirectoryExists(fullPath);

    public bool FileExists(string fullPath) => files.FileExists(fullPath);

    public bool TraversesLink(string fullPath, string? workspaceRoot) =>
        _linkInstalled || files.TraversesLink(fullPath, workspaceRoot);
}
