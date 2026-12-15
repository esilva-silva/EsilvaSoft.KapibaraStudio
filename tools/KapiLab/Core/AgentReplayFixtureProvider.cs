using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class AgentReplayFixtureProvider : IAgentProvider
{
    private TaskCompletionSource<AgentToolResult> _completion = NewCompletion();
    private string _toolName = "list_connections";
    private string _arguments = "{}";

    public string ProviderId => LocalAgentProvider.Id;
    public bool IsLocal => true;
    public List<AgentToolResult> Results { get; } = [];
    internal TaskCompletionSource<AgentToolResult> Completion => _completion;
    internal string ToolName => _toolName;
    internal string Arguments => _arguments;

    public void Reset() { Results.Clear(); _completion = NewCompletion(); }
    public void Configure(string toolName, string arguments) { _toolName = toolName; _arguments = arguments; }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(new AgentReplayFixtureSession(this));

    private static TaskCompletionSource<AgentToolResult> NewCompletion() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
