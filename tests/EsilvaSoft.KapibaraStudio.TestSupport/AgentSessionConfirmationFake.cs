using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentSessionConfirmationFake : IAgentToolConfirmationPrompt
{
    public List<AgentToolConfirmationRequest> Requests { get; } = [];
    public Func<AgentToolConfirmationRequest, CancellationToken, Task<AgentToolConfirmationDecision>> Answer { get; set; } =
        static (_, _) => Task.FromResult(AgentToolConfirmationDecision.ApprovedOnce);

    public Task<AgentToolConfirmationDecision> ConfirmAsync(AgentToolConfirmationRequest request, CancellationToken cancellationToken)
    {
        lock (Requests) Requests.Add(request);
        return Answer(request, cancellationToken);
    }
}
