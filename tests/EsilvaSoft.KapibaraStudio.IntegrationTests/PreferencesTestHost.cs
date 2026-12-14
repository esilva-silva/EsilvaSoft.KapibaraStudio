using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal static class PreferencesTestHost
{
    public static PreferencesWindow Create(PreferencesSection section, AutocompleteSettingsViewModel? local = null,
        AgentSettingsViewModel? providers = null, double width = 960, double height = 620)
    {
        var context = new WorkspaceTestContext();
        var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
        var model = new PreferencesViewModel(workspace, section, local ?? workspace.AutocompletePreferences, providers);
        var window = new PreferencesWindow(model) { Width = width, Height = height };
        window.Closed += (_, _) =>
        {
            workspace.Dispose();
            context.Dispose();
        };
        return window;
    }
}
