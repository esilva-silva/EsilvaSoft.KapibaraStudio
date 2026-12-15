namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Result without a value (delete). <see cref="ErrorCode"/> is a safe, stable code; never paths or data.</summary>
public sealed record AgentPersistenceOutcome(AgentPersistenceStatus Status, string? ErrorCode = null)
{
    public static AgentPersistenceOutcome Success { get; } = new(AgentPersistenceStatus.Succeeded);

    public bool Succeeded => Status == AgentPersistenceStatus.Succeeded;
}
