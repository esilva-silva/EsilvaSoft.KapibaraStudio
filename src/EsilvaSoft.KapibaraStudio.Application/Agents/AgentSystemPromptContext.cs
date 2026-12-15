using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Inputs of the per-turn system prompt: the effective plan (the single source of what is allowed) and names only,
/// never file contents, URIs, credentials or data. <see cref="ToString"/> omits the names.
/// </summary>
public sealed record AgentSystemPromptContext(
    AgentTurnPlan Plan,
    string? WorkspaceFolder = null,
    string? ActiveFileName = null)
{
    public override string ToString() =>
        $"{nameof(AgentSystemPromptContext)} {{ Mode = {Plan?.Mode}, HasWorkspaceFolder = {WorkspaceFolder is not null}, HasActiveFile = {ActiveFileName is not null} }}";
}
