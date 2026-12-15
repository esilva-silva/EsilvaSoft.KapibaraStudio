using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentSchemaSamplingRequest(
    Guid PrincipalId,
    Guid SessionId,
    Guid TurnId,
    AgentOutputDestination Destination,
    Guid ConnectionId,
    Guid SourceGenerationId,
    string Database,
    string Collection,
    int SampleSize,
    long PolicyRevision);
