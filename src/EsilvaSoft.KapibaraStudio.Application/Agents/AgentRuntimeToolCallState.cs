using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed class AgentRuntimeToolCallState(string? descriptorName, bool runtimeDispatch, bool isWrite = false)
{
    public string? DescriptorName { get; } = descriptorName;

    public bool RuntimeDispatch { get; } = runtimeDispatch;

    /// <summary>Registry descriptor risk is not read-only: human approval, one per session, separate deadline.</summary>
    public bool IsWrite { get; } = isWrite;

    public AgentRuntimeInteractionState State { get; set; } = AgentRuntimeInteractionState.Announcing;

    public bool Started { get; set; }

    public bool Terminal { get; set; }
}
