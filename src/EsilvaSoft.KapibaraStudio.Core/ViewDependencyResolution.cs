namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record ViewDependencyResolution(
    IReadOnlyList<string> Chain,
    string? CycleAt = null,
    string? MissingAt = null,
    bool IsTruncated = false)
{
    public bool IsValid => CycleAt is null && MissingAt is null && !IsTruncated;
}
