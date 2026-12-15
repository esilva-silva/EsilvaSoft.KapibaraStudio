namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

public sealed record AgentToolInvocationQuotas(int ConcurrentPerSession, int ConcurrentPerConnection, int ConcurrentGlobal,
    int DefaultCallsPerTurn);
