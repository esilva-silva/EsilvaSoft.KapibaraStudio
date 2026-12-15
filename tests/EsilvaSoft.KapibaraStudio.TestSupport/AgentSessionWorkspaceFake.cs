using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;


namespace EsilvaSoft.KapibaraStudio.Testing;

internal sealed class AgentSessionWorkspaceFake : IAgentWorkspaceContextSource
{
    public AgentWorkspaceContext Context { get; set; } = new(DateTimeOffset.UtcNow);
    public int Captures { get; private set; }
    public AgentWorkspaceContext Capture()
    {
        Captures++;
        return Context;
    }
}
