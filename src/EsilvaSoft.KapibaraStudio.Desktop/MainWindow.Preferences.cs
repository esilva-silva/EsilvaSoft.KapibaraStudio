using Avalonia.Controls;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class MainWindow
{
    private PreferencesWindow? _preferences;

    public PreferencesWindow? ShowPreferences(PreferencesSection section = PreferencesSection.General)
    {
        if (WorkspaceModel is not { } workspace) return null;
        if (_preferences is not null) return _preferences;
        var window = new PreferencesWindow(new PreferencesViewModel(workspace, section))
        {
            Width = Math.Min(1120, Bounds.Width - 40),
            Height = Math.Min(760, Bounds.Height - 40),
            MaxWidth = Bounds.Width - 40,
            MaxHeight = Bounds.Height - 40
        };
        _preferences = window;
        window.Closed += (_, _) =>
        {
            _preferences = null;
            if (section == PreferencesSection.General) MoreActionsButton.Focus();
        };
        _ = window.ShowDialog(this);
        return window;
    }
}
