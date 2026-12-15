using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop;

internal static class LocalizationResolver
{
    public static bool HasTranslation(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> catalog,
        string? language, string key) =>
        catalog.TryGetValue(ApplicationLanguages.Normalize(language), out var selected) && selected.ContainsKey(key);

    public static string Resolve(IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> catalog,
        string? language, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (catalog.TryGetValue(ApplicationLanguages.Normalize(language), out var selected)
            && selected.TryGetValue(key, out var value)) return value;
        if (catalog[ApplicationLanguages.FallbackCode].TryGetValue(key, out value)) return value;
        return "[[" + key + "]]";
    }
}
