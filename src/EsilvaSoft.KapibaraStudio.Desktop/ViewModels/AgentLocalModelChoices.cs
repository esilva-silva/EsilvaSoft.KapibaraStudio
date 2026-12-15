using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class AgentLocalModelChoices
{
    internal static (List<PackageChoice> Choices, string? Choice, bool Missing, string Configured) Project(
        LocalModelOption[] packages,
        AutocompleteSettings settings,
        Func<string?> readSelectedModel,
        Func<string, string> resolve)
    {
        var configured = settings.ModelReference(LocalModelRole.Chat);
        var selected = packages.FirstOrDefault(item => string.Equals(item.Reference, configured,
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));
        var choices = new List<PackageChoice>();
        var profiled = packages.Where(item => AgentModelProfiles.ForInstalledPackage(item.Reference, item.Model?.Metadata) is not null).ToArray();
        var missing = selected is null && settings.ChatModel.Length > 0;
        var automatic = settings.AgentProfile.Length == 0 && selected is not null && profiled.Contains(selected);
        if (!missing && settings.AgentProfile.Length > 0 && selected?.Model?.Name != readSelectedModel())
            selected = profiled.FirstOrDefault(item => item.Model?.Name == readSelectedModel()) ?? selected;
        if (profiled.Length > 0)
        {
            var label = resolve("agentProfileAutomatic");
            if (automatic && readSelectedModel() is not null)
                label += " · " + (packages.FirstOrDefault(item => item.Model?.Name == readSelectedModel())?.Title ?? readSelectedModel());
            choices.Add(new(label, automatic ? selected! : profiled[0], true));
        }
        foreach (var item in packages)
        {
            var label = item.Title;
            if (packages.Count(other => other.Title == label) > 1 || choices.Any(other => other.Label == label))
                label += " · " + item.Reference;
            choices.Add(new(label, item, false));
        }
        var choice = choices.FirstOrDefault(item => item.Automatic == automatic && item.Package == selected)?.Label;
        return (choices, choice, missing, configured);
    }
}
