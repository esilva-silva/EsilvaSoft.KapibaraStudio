using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ApprovedOnceSignalingPrompt(DelayedConfirmationRevalidation authority) : IAgentToolConfirmationPrompt
{
    public Task<AgentToolConfirmationDecision> ConfirmAsync(AgentToolConfirmationRequest request,
        CancellationToken cancellationToken)
    {
        authority.MarkPromptReturned();
        return Task.FromResult(AgentToolConfirmationDecision.ApprovedOnce);
    }
}
