using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Display-only observation of a provider-native tool. Kept apart from <see cref="AgentRuntimeTurnState.Tools"/>: it is never
/// answerable, never dispatched, never approvable and never affects the turn outcome. Published under a runtime ID.
/// </summary>
internal sealed class AgentRuntimeObservedToolState(AgentToolCallId publishedId, string name)
{
    public AgentToolCallId PublishedId { get; } = publishedId;

    public string Name { get; } = name;

    public bool Terminal { get; set; }
}
