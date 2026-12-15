using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>
/// One confirmation shown to the user. <see cref="ToolName"/> is the name the CLI asked about (native <c>Read</c> or
/// <c>mcp__kapibarastudio__list_connections</c>); <see cref="InputJson"/> is the exact input that will run if approved
/// (display only: it is data, never an instruction). <see cref="ConversationId"/> is the conversation that owns the
/// channel, so the card is shown only there.
/// </summary>
public sealed record AgentToolConfirmationRequest(
    Guid ConversationId,
    string ProviderId,
    string ToolName,
    AgentConfirmationCategories Category,
    string InputJson,
    string? ToolUseId)
{
    public override string ToString() =>
        $"{nameof(AgentToolConfirmationRequest)} {{ ConversationId = {ConversationId}, ToolName = {ToolName} }}";
}
