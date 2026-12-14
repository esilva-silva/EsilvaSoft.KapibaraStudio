namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Resolved for one agent session. Only the user's device key is persisted.</summary>
public sealed record DewExecution(string Key, string Name, int ContextTokens, string? Reason = null)
{
    public bool IsCpu => Key == "cpu";
    public int CpuThreads { get; init; }
    public bool CaptureGraph { get; init; }
    public bool ShareBuffer { get; init; } = true;
}
