using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class LocalizationViewModelTestsCatalogFormats
{
    private static readonly HashSet<string> BraceLiterals = new(StringComparer.Ordinal)
    {
        "connectionUriNote", "updateJsonExample", "partialFilter", "collationOptional",
        "wildcardProjection", "validatorJson", "filterReset"
    };

    [Test]
    public void DirectCatalogsHaveTheSameKeysAndArgumentOccurrencesAsEnglish()
    {
        var catalog = DesktopLocalizationCatalog.Catalog;
        var english = catalog[ApplicationLanguages.FallbackCode];
        foreach (var language in ApplicationLanguages.All)
        {
            var translations = catalog[language.Code];
            ValidateDirectKeys(english, translations, language.Code);
            foreach (var (key, reference) in english)
            {
                var translated = translations[key];
                if (BraceLiterals.Contains(key))
                {
                    Assert.That(translated, Does.Contain("{").And.Contain("}"), $"{language.Code}/{key}");
                    continue;
                }

                if (HasBrace(reference) || HasBrace(translated))
                    ValidateFormat(key, language.Code, reference, translated);
            }
        }
    }

    [Test]
    public void ReorderedArgumentsAndEscapedBracesKeepTheSameFormatContract()
    {
        ValidateFormat("fixture", "es", "{{ _id: {0} }} / {1} / {0}", "{1} / {{ _id: {0} }} / {0}");
        var localization = new LocalizationViewModel { Language = "en" };
        Assert.That(localization.Format("identifierFilterLine", "sample"), Is.EqualTo("Filter: { _id: sample }"));
    }

    [TestCase("{0} / {2} / {0}")]
    [TestCase("{0} / {1}")]
    [TestCase("{1} / {1} / {0}")]
    [TestCase("{{ {0} / {1} / {0} }")]
    public void InvalidFormatReportsTheCultureAndKey(string translated)
    {
        var error = Assert.Throws<InvalidDataException>(() => ValidateFormat("fixture-format", "zh-CN", "{0} / {1} / {0}", translated));
        Assert.That(error!.Message, Does.Contain("zh-CN").And.Contain("fixture-format"));
    }

    [Test]
    public void MissingDirectKeyIsReportedEvenWhenEnglishCanProvideIt()
    {
        var english = new Dictionary<string, string>(StringComparer.Ordinal) { ["fallback-only"] = "English" };
        var missing = new Dictionary<string, string>(StringComparer.Ordinal);

        var error = Assert.Throws<InvalidDataException>(() => ValidateDirectKeys(english, missing, "es"));
        Assert.That(error!.Message, Does.Contain("es").And.Contain("fallback-only"));
    }

    [TestCase("""{"duplicated":"same","duplicated":"same"}""", "repeats key 'duplicated'")]
    [TestCase("""{"unfinished":"value" """, "contains invalid JSON")]
    public void InvalidResourceDiagnosesTheCatalogAndLeavesTheStreamWithItsCaller(string json, string problem)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var families = new Dictionary<string, string>(StringComparer.Ordinal);

        var error = Assert.Throws<InvalidDataException>(() =>
            DesktopLocalizationCatalog.ReadTranslations(stream, "es", "workspace", values, families));

        Assert.Multiple(() =>
        {
            Assert.That(error!.Message, Does.Contain("es.workspace.json").And.Contain(problem));
            Assert.That(stream.CanRead, Is.True);
        });
    }

    [Test]
    public void RepeatedKeyInAnotherFamilyReportsBothFamiliesAndKeepsTheOriginalValue()
    {
        const string key = "shared-fixture-key";
        using var first = new MemoryStream("""{"shared-fixture-key":"original"}"""u8.ToArray());
        using var second = new MemoryStream("""{"shared-fixture-key":"replacement"}"""u8.ToArray());
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var families = new Dictionary<string, string>(StringComparer.Ordinal);
        DesktopLocalizationCatalog.ReadTranslations(first, "es", "common", values, families);

        var error = Assert.Throws<InvalidDataException>(() =>
            DesktopLocalizationCatalog.ReadTranslations(second, "es", "workspace", values, families));

        Assert.Multiple(() =>
        {
            Assert.That(error!.Message, Does.Contain("es.workspace.json").And.Contain(key)
                .And.Contain("'workspace'").And.Contain("'common'"));
            Assert.That(values[key], Is.EqualTo("original"));
            Assert.That(families[key], Is.EqualTo("common"));
        });
    }

    private static bool HasBrace(string value) => value.Contains('{') || value.Contains('}');

    private static void ValidateDirectKeys(IReadOnlyDictionary<string, string> english,
        IReadOnlyDictionary<string, string> translations, string culture)
    {
        var missing = english.Keys.Except(translations.Keys, StringComparer.Ordinal).ToArray();
        var extra = translations.Keys.Except(english.Keys, StringComparer.Ordinal).ToArray();
        if (missing.Length != 0 || extra.Length != 0)
            throw new InvalidDataException($"{culture}: missing keys [{string.Join(", ", missing)}]; extra keys [{string.Join(", ", extra)}].");
    }

    private static void ValidateFormat(string key, string culture, string reference, string translated)
    {
        var expected = ParseComposite(reference, key, ApplicationLanguages.FallbackCode);
        var actual = ParseComposite(translated, key, culture);
        if (expected.MinimumArgumentCount != actual.MinimumArgumentCount ||
            !ArgumentIndices(expected).SequenceEqual(ArgumentIndices(actual)))
            throw new InvalidDataException($"{culture}/{key}: incompatible composite format arguments.");
    }

    private static CompositeFormat ParseComposite(string text, string key, string culture)
    {
        try { return CompositeFormat.Parse(text); }
        catch (FormatException exception)
        {
            throw new InvalidDataException($"{culture}/{key}: invalid composite format.", exception);
        }
    }

    private static IEnumerable<int> ArgumentIndices(CompositeFormat format)
    {
        var occurrences = new List<int>();
        var arguments = new object?[format.MinimumArgumentCount];
        for (var index = 0; index < arguments.Length; index++)
            arguments[index] = new LocalizationFormatArgument(index, occurrences);
        _ = string.Format(CultureInfo.InvariantCulture, format, arguments);
        return occurrences.Order();
    }
}
