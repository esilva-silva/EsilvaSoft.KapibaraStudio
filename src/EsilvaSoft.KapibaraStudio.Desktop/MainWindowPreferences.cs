using Avalonia.Controls;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

internal sealed class MainWindowPreferences
{
    private PreferencesWindow? _preferences;

    internal PreferencesWindow? Show(MainWindow owner, PreferencesSection section, Action restoreFocus)
    {
        if (owner.WorkspaceModel is not { } workspace) return null;
        if (_preferences is not null) return _preferences;
        var window = new PreferencesWindow(new PreferencesViewModel(workspace, section))
        {
            Width = Math.Min(1120, owner.Bounds.Width - 40),
            Height = Math.Min(760, owner.Bounds.Height - 40),
            MaxWidth = owner.Bounds.Width - 40,
            MaxHeight = owner.Bounds.Height - 40
        };
        _preferences = window;
        window.Closed += (_, _) =>
        {
            _preferences = null;
            if (section == PreferencesSection.General) restoreFocus();
        };
        _ = window.ShowDialog(owner);
        return window;
    }
}
