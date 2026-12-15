using System.Collections.ObjectModel;
using System.Globalization;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class AgentProfileCatalog
{
    private const double GiB = 1024d * 1024 * 1024;
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);

    internal static ObservableCollection<AgentProfileOption> CreateAgentProfiles()
    {
        var options = new ObservableCollection<AgentProfileOption> { new("", null) };
        foreach (var profile in AgentModelProfiles.All.OrderBy(p => p.Id == AgentModelProfiles.StandardFp16.Id)) options.Add(new(profile.Id, profile));
        foreach (var option in options) Localize(option);
        return options;
    }

    internal static void Localize(AgentProfileOption option)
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

}
