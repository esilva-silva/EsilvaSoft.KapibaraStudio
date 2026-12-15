using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal static class MongoDatabasePackageFormat
{
    internal const int CurrentFormatVersion = 3;
    internal static readonly JsonSerializerOptions ManifestJsonOptions = new() { WriteIndented = true };
    internal static readonly string[] GeneratedIndexFields = ["name", "key", "ns", "v", "buildUUID", "ready"];
    internal static bool IsSystemNamespace(string name) => name.StartsWith("system.", StringComparison.OrdinalIgnoreCase);
}
