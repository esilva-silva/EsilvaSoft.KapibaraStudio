using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>An execution provider device reported by ONNX Runtime.</summary>
public sealed record OnnxEpDevice(string ExecutionProvider, AiAccelerationMode Kind, string? Description, long? MemoryBytes = null, int? AdapterIndex = null)
{
    public string? Vendor { get; init; }
    /// <summary>Locally unique identifier of the DXGI adapter, when the runtime reports it (WinML metadata <c>LUID</c>).</summary>
    public ulong? Luid { get; init; }
}
