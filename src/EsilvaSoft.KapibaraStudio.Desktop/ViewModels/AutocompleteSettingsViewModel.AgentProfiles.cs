using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed record DewDeviceOption(string Key, string Label)
{
    public override string ToString() => Label;
}

public sealed partial class AutocompleteSettingsViewModel
{
    [ObservableProperty] private DewDeviceOption? _selectedDewDevice;
    [ObservableProperty] private IReadOnlyList<DewDeviceOption> _dewDevices = [];
    public bool ShowDewDevice => ChatEnabled && SelectedAgentProfile?.Id is "" or "nano";
    public string DewStatus => service.Status.DewRoute is { } route
        ? $"{route.Name} · {route.ContextTokens} tokens" + (route.Reason is null ? "" : " · " + T(route.Reason)) : "";

    private void RefreshDewDevices(string key)
    {
        var options = new List<DewDeviceOption> { new("", T("agentProfileAutomatic")) };
        options.AddRange(_hardware.Where(h => h.IsAvailable && h.DeviceKey is not null)
            .Select(h => new DewDeviceOption(h.DeviceKey!, h.Name)));
        options.Add(new("cpu", "CPU"));
        if (!options.Any(option => option.Key == key)) options.Add(new(key, key + " · " + T("dewMissing")));
        DewDevices = options;
        SelectedDewDevice = options.First(option => option.Key == key);
    }

    private const double GiB = 1024d * 1024 * 1024;

    /// <summary>Automatic first, then the DirectML profiles from the smallest; unpublished ones stay listed and say so.</summary>
    public ObservableCollection<AgentProfileOption> AgentProfiles { get; } = CreateAgentProfiles();

    /// <summary>Saved profile id; empty is automatic (the largest installed profile that fits the GPU budget).</summary>
    [ObservableProperty] private AgentProfileOption? _selectedAgentProfile;

    /// <summary>Idle minutes before the resident agent model is unloaded; separate from the autocomplete timeout.</summary>
    [ObservableProperty] private decimal _agentModelIdleTimeoutMinutes = 5;

    public string AgentProfileDetail => SelectedAgentProfile?.Detail ?? "";

    /// <summary>A fixed profile skips the memory check: the turn may still reduce context or fall to a smaller profile.</summary>
    public string AgentProfileWarning => ChatEnabled && SelectedAgentProfile?.Profile is { } profile
        ? profile.Id == "nano" ? T("dewPolicy") : profile.IsPublished
            ? F("agentProfileOverrideWarning", profile.DisplayName)
            : F("agentProfileNotPublishedWarning", profile.DisplayName)
        : "";

    public bool HasAgentProfileWarning => AgentProfileWarning.Length > 0;

    partial void OnSelectedAgentProfileChanged(AgentProfileOption? value)
    {
        OnPropertyChanged(nameof(ShowDewDevice));
        OnPropertyChanged(nameof(AgentProfileDetail));
        OnPropertyChanged(nameof(AgentProfileWarning));
        OnPropertyChanged(nameof(HasAgentProfileWarning));
    }

    private static ObservableCollection<AgentProfileOption> CreateAgentProfiles()
    {
        var options = new ObservableCollection<AgentProfileOption> { new("", null) };
        foreach (var profile in AgentModelProfiles.All.OrderBy(p => p.Id == AgentModelProfiles.StandardFp16.Id)) options.Add(new(profile.Id, profile));
        foreach (var option in options) Localize(option);
        return options;
    }

    private static void Localize(AgentProfileOption option)
    {
        if (option.Profile is not { } profile)
        {
            option.Label = T("agentProfileAutomatic");
            option.Detail = T("agentProfileAutomaticDetail");
            return;
        }
        option.Label = profile.IsExperimental ? F("agentProfileExperimental", profile.DisplayName) : profile.DisplayName;
        if (profile.Id == AgentModelProfiles.Ocean.Id) option.Label += " — " + T("kapiFlagship");
        if (profile.Id == AgentModelProfiles.StandardFp16.Id) option.Label += " — " + T("kapiLegacy");
        var reasoning = profile.Reasoning switch
        {
            AgentProfileReasoning.None => T("agentProfileReasoningNone"),
            AgentProfileReasoning.ShortSwitchable => F("agentProfileReasoningShort", profile.ReasoningBudgetTokens),
            _ => T("agentProfileReasoningPackage"),
        };
        var vram = (profile.MinimumVramBytes / GiB).ToString("0.0", CultureInfo.CurrentCulture);
        option.Detail = profile.Id == "nano" ? F("dewLimits", profile.MaxNewTokens, profile.MaxToolCallsPerTurn, reasoning)
            : F("agentProfileLimits", profile.MaxLength, profile.MaxNewTokens, profile.MaxToolCallsPerTurn, vram, reasoning);
    }

    private void LoadAgentProfile(AutocompleteSettings settings)
    {
        SelectedAgentProfile = AgentProfiles.FirstOrDefault(option => option.Id == settings.AgentProfile) ?? AgentProfiles[0];
        AgentModelIdleTimeoutMinutes = settings.AgentModelIdleTimeoutMinutes;
    }

    private void RefreshAgentProfileLanguage()
    {
        RefreshDewDevices(SelectedDewDevice?.Key ?? "");
        foreach (var option in AgentProfiles) Localize(option);
        OnSelectedAgentProfileChanged(SelectedAgentProfile);
    }
}
