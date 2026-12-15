namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record AiHardwareProfile(string Vendor, string Name, long MemoryBytes)
{
    public AiHardwareTier Tier => AiHardwareTiers.For(MemoryBytes);
    public double MemoryGiB => MemoryBytes / 1024d / 1024d / 1024d;
    public string TierLabel => AiHardwareTiers.Label(Tier);
    public override string ToString() => $"{Vendor} {Name} — {MemoryGiB:0.#} GiB — {TierLabel}";
}
