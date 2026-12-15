using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class Creator : IAgentWorkspaceFileCreator
{
    public int Calls { get; private set; }
    public string? Content { get; private set; }
    public Action? BeforeCommit { get; set; }
    public async Task<AgentFileCreationStatus> CreateAsync(string root, string relativePath, string content,
        IReadOnlyList<string> exclusions, Func<CancellationToken, Task<bool>> authorizeCommit, CancellationToken token)
    {
        Calls++; BeforeCommit?.Invoke();
        if (!await authorizeCommit(token)) return AgentFileCreationStatus.PermissionDenied;
        Content = content; return AgentFileCreationStatus.Created;
    }
}
