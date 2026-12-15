using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Testing;


internal sealed class ScriptedWritePrompt : IAgentWriteApprovalPrompt
{
    private readonly object _gate = new();
    private readonly List<AgentWriteApprovalPrompt> _prompts = [];

    public Func<AgentWriteApprovalPrompt, CancellationToken, Task<AgentApprovalOutcome?>> Handler { get; set; } =
        static (_, _) => Task.FromResult<AgentApprovalOutcome?>(AgentApprovalOutcome.Granted);

    public IReadOnlyList<AgentWriteApprovalPrompt> Prompts
    {
        get { lock (_gate) return _prompts.ToArray(); }
    }

    public Task<AgentApprovalOutcome?> RequestDecisionAsync(AgentWriteApprovalPrompt prompt,
        CancellationToken cancellationToken)
    {
        lock (_gate) _prompts.Add(prompt);
        return Handler(prompt, cancellationToken);
    }
}
