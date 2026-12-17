using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class AutocompleteSettingsAgentProfileTests
{
    private static AutocompleteSettingsViewModel Preferences(AutocompleteSettings settings)
    {
        var preferences = new AutocompleteSettingsViewModel(new CompletionServiceFake(), null, _ => Task.CompletedTask);
        preferences.Load(settings);
        return preferences;
    }

    [Test]
    public void LegacyPreferencesOpenAsAutomaticWithFiveMinuteAgentIdle()
    {
        var legacy = JsonSerializer.Deserialize<AutocompleteSettings>("{}")!;
        var preferences = Preferences(legacy);

        Assert.That(preferences.SelectedAgentProfile?.Id, Is.Empty);
        Assert.That(preferences.AgentModelIdleTimeoutMinutes, Is.EqualTo(5));
        Assert.That(preferences.HasAgentProfileWarning, Is.False);
        var snapshot = preferences.Snapshot();
        Assert.That(snapshot.AgentProfile, Is.Empty);
        Assert.That(snapshot.AgentModelIdleTimeoutMinutes, Is.EqualTo(5));
    }

    private static readonly string[] ExpectedProfileIds = ["", "nano", "lite", "lite-b", "standard-int4", "ocean-fp16", "standard-fp16"];

    [Test]
    public void TheChoiceListsAutomaticThenEveryProfileFromTheSmallest()
    {
        var preferences = Preferences(new AutocompleteSettings());

        Assert.That(preferences.AgentProfiles.Select(option => option.Id),
            Is.EqualTo(ExpectedProfileIds));
        Assert.That(preferences.AgentProfiles.Single(option => option.Id == AgentModelProfiles.StandardInt4.Id).Label,
            Does.Contain(AgentModelProfiles.StandardInt4.DisplayName).And.Not.EqualTo(AgentModelProfiles.StandardInt4.DisplayName),
            "The experimental profile must say so in its label.");
    }

    [Test]
    public void AFixedProfileRoundTripsAndWarnsThatTheMemoryCheckIsSkipped()
    {
        var preferences = Preferences(new AutocompleteSettings());
        preferences.SelectedAgentProfile = preferences.AgentProfiles.Single(option => option.Id == AgentModelProfiles.StandardFp16.Id);
        preferences.AgentModelIdleTimeoutMinutes = 12;

        Assert.That(preferences.HasAgentProfileWarning, Is.True);
        var restored = JsonSerializer.Deserialize<AutocompleteSettings>(JsonSerializer.Serialize(preferences.Snapshot()))!;
        Assert.That(restored.AgentProfile, Is.EqualTo(AgentModelProfiles.StandardFp16.Id));
        Assert.That(restored.AgentModelIdleTimeoutMinutes, Is.EqualTo(12));

        var reopened = Preferences(restored);
        Assert.That(reopened.SelectedAgentProfile?.Id, Is.EqualTo(AgentModelProfiles.StandardFp16.Id));
    }

    [Test]
    public void AnUnpublishedProfileSaysSoInsteadOfPromisingADownload()
    {
        // Dew (nano) always shows its device policy instead, published or not.
        var unpublished = AgentModelProfiles.All.FirstOrDefault(profile => !profile.IsPublished && profile.Id != AgentModelProfiles.Nano.Id);
        if (unpublished is null) Assert.Ignore("Every profile is published; nothing to warn about.");
        var preferences = Preferences(new AutocompleteSettings { AgentProfile = unpublished.Id });
        var published = Preferences(new AutocompleteSettings { AgentProfile = AgentModelProfiles.Ocean.Id });

        Assert.That(preferences.AgentProfileWarning, Is.Not.EqualTo(published.AgentProfileWarning));
        Assert.That(preferences.AgentProfileWarning, Does.Contain(unpublished.DisplayName));
    }

    [Test]
    public void TheWarningFollowsTheAgentSwitch()
    {
        var preferences = Preferences(new AutocompleteSettings { AgentProfile = AgentModelProfiles.Lite.Id });
        Assert.That(preferences.HasAgentProfileWarning, Is.True);

        preferences.ChatEnabled = false;
        Assert.That(preferences.HasAgentProfileWarning, Is.False);
        Assert.That(preferences.Snapshot().AgentProfile, Is.EqualTo(AgentModelProfiles.Lite.Id), "Turning the agent off keeps the saved profile.");
    }

    [Test]
    public void AnUnknownSavedProfileFallsBackToAutomatic()
    {
        var preferences = Preferences(new AutocompleteSettings { AgentProfile = "retired-profile" });

        Assert.That(preferences.SelectedAgentProfile?.Id, Is.Empty);
        Assert.That(preferences.Snapshot().AgentProfile, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(1441)]
    [TestCase(2.5)]
    public void AnInvalidAgentIdleTimeoutIsRejected(decimal minutes)
    {
        var preferences = Preferences(new AutocompleteSettings());
        preferences.AgentModelIdleTimeoutMinutes = minutes;

        Assert.Throws<ArgumentException>(() => preferences.Snapshot());
    }
}
