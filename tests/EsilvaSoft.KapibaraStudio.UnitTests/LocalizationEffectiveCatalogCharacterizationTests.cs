using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class LocalizationEffectiveCatalogCharacterizationTests
{
    private static readonly string[] BrandingKeys =
    [
        "updateReady",
        "updatePackageManagedTitle",
        "updateReadyPrompt",
        "aiCatalogContextContract",
    ];
    private static readonly string[] ResourceFamilies = ["common", "connections", "workspace", "agents", "settings", "errors"];

    [Test]
    public void EachCultureHasSixEmbeddedCatalogsAndTheEmbeddedIndexDefinesPublicOrder()
    {
        const string prefix = "EsilvaSoft.KapibaraStudio.Desktop.Localization.";
        const string indexName = prefix + "key-order.json";
        var assembly = typeof(LocalizationViewModel).Assembly;
        var cultures = ApplicationLanguages.All.Select(language => language.Code);
        var catalogs = cultures.SelectMany(culture => ResourceFamilies.Select(family => $"{prefix}{culture}.{family}.json")).ToArray();
        Assert.That(catalogs, Has.Length.EqualTo(24));
        Assert.That(assembly.GetManifestResourceNames().Where(name => name.StartsWith(prefix, StringComparison.Ordinal)),
            Is.EquivalentTo(catalogs.Append(indexName)));

        using var indexStream = assembly.GetManifestResourceStream(indexName)!;
        using var index = JsonDocument.Parse(indexStream);
        var ordered = index.RootElement.EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.That(LocalizationViewModel.TranslationKeys, Is.EqualTo(ordered));
    }

    [Test]
    public void EffectiveValuesResolveExactlyAsTheInitializedCatalog()
    {
        var catalog = DesktopLocalizationCatalog.Catalog;
        var keys = catalog.Values
            .SelectMany(static language => language.Keys)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        foreach (var language in ApplicationLanguages.All.OrderBy(static item => item.Code, StringComparer.Ordinal))
        {
            Assert.That(catalog.TryGetValue(language.Code, out var directValues), Is.True, language.Code);
            var localization = new LocalizationViewModel { Language = language.Code };

            foreach (var key in keys)
            {
                Assert.That(directValues!.TryGetValue(key, out var expected), Is.True, $"Missing direct value: {language.Code}/{key}");
                Assert.That(localization.HasTranslation(key), Is.True, $"Value must be explicit: {language.Code}/{key}");
                Assert.That(localization.Resolve(key), Is.EqualTo(expected), $"Resolved value changed: {language.Code}/{key}");
            }

            foreach (var key in BrandingKeys)
            {
                Assert.That(directValues!.TryGetValue(key, out var brandingValue), Is.True, $"Branding value must be captured: {language.Code}/{key}");
                Assert.That(brandingValue, Does.Contain(Branding.ProductName), $"Branding token must be resolved: {language.Code}/{key}");
            }
        }
    }

    [Test]
    public void PublishedCatalogRejectsWritesAtBothLevels()
    {
        var catalog = DesktopLocalizationCatalog.Catalog;
        var english = catalog[ApplicationLanguages.FallbackCode];
        const string key = "language";
        var value = english[key];

        Assert.Multiple(() =>
        {
            if (catalog is IDictionary<string, IReadOnlyDictionary<string, string>> languages)
            {
                Assert.That(languages.IsReadOnly, Is.True);
                Assert.Throws<NotSupportedException>(() => { languages[ApplicationLanguages.FallbackCode] = english; });
            }

            if (english is IDictionary<string, string> translations)
            {
                Assert.That(translations.IsReadOnly, Is.True);
                Assert.Throws<NotSupportedException>(() => { translations[key] = value; });
            }
        });
    }

    [Test]
    public void PublicTranslationKeysMatchesTheEffectiveKeyUnion()
    {
        var expected = DesktopLocalizationCatalog.Catalog.Values
            .SelectMany(static language => language.Keys)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var actual = LocalizationViewModel.TranslationKeys
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.That(actual, Is.EqualTo(expected));
    }
}
