using System.Text;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Resultado da detecção; o caminho é local do usuário e nunca vai para eventos do chat.</summary>
public sealed record ClaudeCodeInstallation(
    ClaudeCodeInstallationState State,
    string? ExecutablePath = null,
    ClaudeCodeVersion? Version = null)
{
    public bool IsUsable => State == ClaudeCodeInstallationState.Found && ExecutablePath is not null && Version is not null;
}
