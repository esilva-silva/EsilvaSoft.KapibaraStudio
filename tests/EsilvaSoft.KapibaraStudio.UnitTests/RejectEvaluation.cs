using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RejectEvaluation : IAgentPermissionEvaluator
{
    public int Calls { get; private set; }
    public Task<AgentPermissionDecision> EvaluateAsync(AgentPermissionRequest request,
        CancellationToken cancellationToken)
    {
        Calls++;
        throw new AssertionException("Dynamic target reached permission evaluation.");
    }
}
