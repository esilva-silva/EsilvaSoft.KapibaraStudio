using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture]
public sealed class LocalizationCatalogSnapshotIntegrationTests
{
    private static readonly JsonSerializerOptions SnapshotJsonOptions = new() { WriteIndented = true };

    [Test, Explicit("Emite os snapshots manuais pré-migração no WorkDirectory do IntegrationTests.")]
    public void EmitEffectiveCatalogValueAndKeyOrderSnapshots()
    {
        var catalog = DesktopLocalizationCatalog.Catalog;
        var keys = catalog.Values
            .SelectMany(static language => language.Keys)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var valuesSnapshot = new SortedDictionary<string, SortedDictionary<string, string>>(StringComparer.Ordinal);

        foreach (var language in ApplicationLanguages.All.OrderBy(static item => item.Code, StringComparer.Ordinal))
        {
            if (!catalog.TryGetValue(language.Code, out var directValues))
                throw new InvalidDataException($"Missing catalog for {language.Code}.");
            var localization = new LocalizationViewModel { Language = language.Code };
            var values = new SortedDictionary<string, string>(StringComparer.Ordinal);

            foreach (var key in keys)
            {
                if (!directValues.TryGetValue(key, out var expected) || !localization.HasTranslation(key))
                    throw new InvalidDataException($"Missing explicit localization value: {language.Code}/{key}.");
                var resolved = localization.Resolve(key);
                if (!string.Equals(resolved, expected, StringComparison.Ordinal))
                    throw new InvalidDataException($"Resolved value differs from catalog: {language.Code}/{key}.");
                values.Add(key, resolved);
            }
            valuesSnapshot.Add(language.Code, values);
        }

        var workDirectory = Path.GetFullPath(TestContext.CurrentContext.WorkDirectory);
        var valuesPath = Path.Combine(workDirectory, "localization-effective-snapshot.json");
        var valuesJson = JsonSerializer.Serialize(valuesSnapshot, SnapshotJsonOptions);
        File.WriteAllText(valuesPath, valuesJson, new UTF8Encoding(false));
        TestContext.AddTestAttachment(valuesPath, "Effective localization values before JSON migration");

        var keysPath = Path.Combine(workDirectory, "localization-effective-keys.json");
        var keysJson = JsonSerializer.Serialize(LocalizationViewModel.TranslationKeys, SnapshotJsonOptions);
        File.WriteAllText(keysPath, keysJson, new UTF8Encoding(false));
        TestContext.AddTestAttachment(keysPath, "Effective localization key order before JSON migration");
    }
}
