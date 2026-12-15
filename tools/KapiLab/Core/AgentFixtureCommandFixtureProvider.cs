using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class AgentFixtureCommandFixtureProvider : IAgentProvider
{
    private TaskCompletionSource<AgentToolResult> _completion = NewCompletion();
    private string _tool = "";
    private string _arguments = "{}";
    private int _calls;

    public string ProviderId => "local";
    public bool IsLocal => true;
    public List<AgentToolResult> Results { get; } = [];
    internal string Tool => _tool;
    internal string Arguments => _arguments;
    internal int Calls => _calls;
    internal TaskCompletionSource<AgentToolResult> Completion
    {
        get => _completion;
        set => _completion = value;
    }

    internal void Reset(string tool, string arguments, int calls)
    {
        _tool = tool;
        _arguments = arguments;
        _calls = calls;
        Results.Clear();
        _completion = NewCompletion();
    }

    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
        Task.FromResult<IAgentSession>(new AgentFixtureCommandFixtureSession(this));

    private static TaskCompletionSource<AgentToolResult> NewCompletion() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
