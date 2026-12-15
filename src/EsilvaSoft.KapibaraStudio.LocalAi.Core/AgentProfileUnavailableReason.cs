using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>Why no agent profile can be used.</summary>
public enum AgentProfileUnavailableReason
{
    None,
    /// <summary>No DirectML device or budget (Linux, no compatible GPU, DXGI failure). There is no CPU alternative.</summary>
    DirectMlUnavailable,
    /// <summary>No package of a published agent profile is installed.</summary>
    NoProfileInstalled,
    /// <summary>The manually chosen profile is not installed.</summary>
    OverrideNotInstalled,
    /// <summary>No installed profile fits the GPU budget and the available memory, even with a reduced context.</summary>
    InsufficientMemory,
}
