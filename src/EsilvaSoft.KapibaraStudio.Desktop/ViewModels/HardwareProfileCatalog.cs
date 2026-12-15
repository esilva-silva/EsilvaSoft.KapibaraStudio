using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class HardwareProfileCatalog
{
    internal static bool IsValid(AiHardwareProfileSettings profile) =>
        !string.IsNullOrWhiteSpace(profile.Name) && profile.MemoryBytes > 0 && profile.MemoryBytes <= 1024L * 1024 * 1024 * 1024;

    internal static string SerializeCustom(IEnumerable<AiHardwareProfileSettings> profiles)
    {
        var custom = profiles.Where(profile => !string.Equals(profile.Vendor, "Tier", StringComparison.Ordinal)).ToArray();
        return custom.Length == 0 ? "" : JsonSerializer.Serialize(custom);
    }
}
