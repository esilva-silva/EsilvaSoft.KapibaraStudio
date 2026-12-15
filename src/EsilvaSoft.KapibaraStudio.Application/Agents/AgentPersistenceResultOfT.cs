namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Result with a value, present only when <see cref="Succeeded"/>. Create it through <see cref="AgentPersistenceResult"/>.</summary>
public sealed record AgentPersistenceResult<T>(AgentPersistenceStatus Status, T? Value = default, string? ErrorCode = null)
{
    public bool Succeeded => Status == AgentPersistenceStatus.Succeeded;
}
