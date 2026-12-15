namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;


/// <summary>
/// Side-effect free availability. <see cref="CredentialVerified"/> stays false: a stored key is only proven valid by a
/// real request, which this check never makes (invalid/expired keys surface as <c>AuthenticationFailed</c> in a turn).
/// </summary>
public sealed record OpenAiAgentAvailability(
    bool IsAvailable,
    OpenAiAgentUnavailableReason Reason,
    OpenAiAgentCapabilities Capabilities,
    IReadOnlyList<string> Models,
    string? DefaultModel)
{
    public bool CredentialVerified { get; }
}
