namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

/// <summary>Why no GPU memory budget is available for the DirectML agent.</summary>
public enum GpuBudgetUnavailableReason
{
    None,
    /// <summary>DirectML exists only on Windows: the DirectML agent is unavailable on this system.</summary>
    NotWindows,
    /// <summary>The runtime of this build reports no DirectML GPU device.</summary>
    NoDirectMlDevice,
    /// <summary>No DXGI adapter has the LUID or adapter number of the DirectML device.</summary>
    AdapterNotMatched,
    /// <summary>DXGI could not be queried on this machine.</summary>
    QueryFailed,
}
