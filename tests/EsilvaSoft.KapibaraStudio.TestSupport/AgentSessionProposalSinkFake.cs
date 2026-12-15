using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentSessionProposalSinkFake : IAgentEditProposalSink
{
    public List<AgentEditProposal> Proposals { get; } = [];
    public AgentEditProposalSubmission Answer { get; set; } = new(AgentEditProposalSubmissionStatus.Registered);
    public AgentEditProposalSubmission Submit(AgentEditProposal proposal)
    {
        Proposals.Add(proposal);
        return Answer;
    }
}
