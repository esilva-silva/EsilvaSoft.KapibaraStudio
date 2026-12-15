using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MutatingEvaluator(IAgentPermissionEvaluator inner, Action mutation) : IAgentPermissionEvaluator
{
    public int Calls { get; private set; }
    public async Task<AgentPermissionDecision> EvaluateAsync(AgentPermissionRequest request, CancellationToken cancellationToken)
    {
        var decision = await inner.EvaluateAsync(request, cancellationToken);
        if (++Calls == 3) mutation();
        return decision;
    }
}
