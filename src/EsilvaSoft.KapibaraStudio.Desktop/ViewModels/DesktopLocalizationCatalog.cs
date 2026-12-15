using System.Collections.ObjectModel;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class DesktopLocalizationCatalog
{
    private const string ResourcePrefix = "EsilvaSoft.KapibaraStudio.Desktop.Localization.";
    private const string ProductNameMarker = "@@ProductName@@";
    private static readonly string[] Families = ["common", "connections", "workspace", "agents", "settings", "errors"];
    private static readonly HashSet<string> BrandingKeys = new(StringComparer.Ordinal)
    {
        "updateReady", "updatePackageManagedTitle", "updateReadyPrompt", "aiCatalogContextContract"
    };

    internal static IReadOnlyCollection<string> EffectiveKeys { get; }
    internal static IReadOnlyCollection<string> AgentKeys { get; }
    internal static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Catalog { get; }

    static DesktopLocalizationCatalog()
    {
        var index = ReadKeyOrder();
        var familiesByKey = new Dictionary<string, string>(StringComparer.Ordinal);
        var catalog = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        foreach (var language in ApplicationLanguages.All.OrderBy(language => language.Code != ApplicationLanguages.FallbackCode))
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var family in Families)
            {
                using var stream = OpenResource($"{language.Code}.{family}.json");
                ReadTranslations(stream, language.Code, family, values, familiesByKey);
            }

            // Keep dictionary traversal in the original order for language change notifications.
            var ordered = index.Where(values.ContainsKey)
                .ToDictionary(key => key, key => values[key], StringComparer.Ordinal);
            catalog.Add(language.Code, new ReadOnlyDictionary<string, string>(ordered));
        }

        var indexed = index.ToHashSet(StringComparer.Ordinal);
        if (!indexed.SetEquals(familiesByKey.Keys))
        {
            var missing = familiesByKey.Keys.Except(indexed, StringComparer.Ordinal);
            var extra = index.Except(familiesByKey.Keys, StringComparer.Ordinal);
            throw new InvalidDataException(
                $"Localization key-order.json differs from the catalog. Missing: {string.Join(", ", missing)}. Extra: {string.Join(", ", extra)}.");
        }

        EffectiveKeys = Array.AsReadOnly(index);
        AgentKeys = Array.AsReadOnly(index.Where(key => familiesByKey[key] == "agents").ToArray());
        Catalog = new ReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>(catalog);
    }

    private static string[] ReadKeyOrder()
    {
        const string file = "key-order.json";
        using var stream = OpenResource(file);
        using var document = ParseResource(stream, file);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"Localization resource '{file}' must be an array of keys.");

        var keys = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || item.GetString() is not { Length: > 0 } key
                || string.IsNullOrWhiteSpace(key))
                throw new InvalidDataException($"Localization resource '{file}' has an invalid key.");
            if (!seen.Add(key))
                throw new InvalidDataException($"Localization resource '{file}' repeats key '{key}'.");
            keys.Add(key);
        }
        return keys.ToArray();
    }

    internal static void ReadTranslations(Stream stream, string culture, string family, Dictionary<string, string> values,
        Dictionary<string, string> familiesByKey)
    {
        var file = $"{culture}.{family}.json";
        using var document = ParseResource(stream, file);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"Localization resource '{file}' must be an object of translations.");

        foreach (var item in document.RootElement.EnumerateObject())
        {
            if (item.Value.ValueKind != JsonValueKind.String || item.Value.GetString() is not { } text
                || string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(item.Name))
                throw new InvalidDataException($"Localization resource '{file}' has an invalid entry for '{item.Name}'.");
            if (familiesByKey.TryGetValue(item.Name, out var previousFamily) && previousFamily != family)
                throw new InvalidDataException($"Localization resource '{file}' places '{item.Name}' in both '{family}' and '{previousFamily}'.");
            familiesByKey[item.Name] = family;
            if (!values.TryAdd(item.Name, ApplyBranding(file, item.Name, text)))
                throw new InvalidDataException($"Localization resource '{file}' repeats key '{item.Name}' for '{culture}'.");
        }
    }

    private static string ApplyBranding(string file, string key, string text)
    {
        var index = text.IndexOf(ProductNameMarker, StringComparison.Ordinal);
        if (BrandingKeys.Contains(key))
        {
            if (index >= 0 && index == text.LastIndexOf(ProductNameMarker, StringComparison.Ordinal))
                return text.Replace(ProductNameMarker, Branding.ProductName, StringComparison.Ordinal);
        }
        else if (index < 0)
        {
            return text;
        }

        throw new InvalidDataException($"Localization resource '{file}' has an invalid product name marker for '{key}'.");
    }

    private static Stream OpenResource(string file) =>
        typeof(DesktopLocalizationCatalog).Assembly.GetManifestResourceStream(ResourcePrefix + file)
        ?? throw new InvalidDataException($"Localization resource '{ResourcePrefix}{file}' was not embedded.");

    private static JsonDocument ParseResource(Stream stream, string file)
    {
        try { return JsonDocument.Parse(stream); }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"Localization resource '{ResourcePrefix}{file}' contains invalid JSON.", exception);
        }
    }
}
