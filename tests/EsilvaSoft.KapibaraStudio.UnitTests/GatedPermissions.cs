using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class GatedPermissions(IAgentPermissionEvaluator inner) : IAgentPermissionEvaluator
{
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<AgentPermissionDecision> EvaluateAsync(AgentPermissionRequest request,
        CancellationToken cancellationToken)
    {
        var decision = await inner.EvaluateAsync(request, cancellationToken);
        Entered.TrySetResult();
        await Release.Task.WaitAsync(cancellationToken);
        return decision;
    }
}
