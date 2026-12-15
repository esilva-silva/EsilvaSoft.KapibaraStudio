namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Factories for <see cref="AgentPersistenceResult{T}"/>.</summary>
public static class AgentPersistenceResult
{
    public static AgentPersistenceResult<T> Success<T>(T value) => new(AgentPersistenceStatus.Succeeded, value);

    public static AgentPersistenceResult<T> Failure<T>(AgentPersistenceStatus status, string? errorCode = null) =>
        status == AgentPersistenceStatus.Succeeded
            ? throw new ArgumentException("Falha exige um status diferente de sucesso.", nameof(status))
            : new(status, default, errorCode);
}
