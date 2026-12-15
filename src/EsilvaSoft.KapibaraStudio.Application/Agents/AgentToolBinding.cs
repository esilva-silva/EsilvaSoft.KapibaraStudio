using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Registry inputs owned by the trusted side of the runtime.</summary>
public sealed record AgentToolBinding(
    AgentPrincipal Principal,
    AgentOutputDestination Destination,
    AgentOutputDataScope OutputDataScope);
