using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class AgentCatalogInvokeFixtureProvider : IAgentProvider
{
    private TaskCompletionSource<AgentToolResult> _completion = NewCompletion();
    private string _toolName = "list_connections";
    private string _arguments = "{}";

    public string ProviderId => LocalAgentProvider.Id;
    public bool IsLocal => true;
    public List<AgentToolResult> Results { get; } = [];

    public void Reset(string toolName, string arguments)
    {
        Results.Clear();
        _toolName = toolName;
        _arguments = arguments;
        _completion = NewCompletion();
    }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(new AgentCatalogInvokeFixtureSession(this));

    internal TaskCompletionSource<AgentToolResult> Completion => _completion;
    internal string ToolName => _toolName;
    internal string Arguments => _arguments;
    private static TaskCompletionSource<AgentToolResult> NewCompletion() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
