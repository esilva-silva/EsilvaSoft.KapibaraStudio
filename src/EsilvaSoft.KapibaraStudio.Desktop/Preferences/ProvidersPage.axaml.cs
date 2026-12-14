using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>
/// Provider settings. Opening it lists capabilities only; it never starts authentication or runs a CLI. The global
/// sign-out confirmation and "Copy command" are view concerns; every account operation lives in the ViewModel.
/// </summary>
public partial class ProvidersPage : UserControl
{
    public ProvidersPage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is AgentSettingsViewModel model)
                model.ConfirmSignOut = ConfirmSignOutAsync;
        };
    }

    /// <summary>The confirmation window currently shown (for tests and focus return).</summary>
    public AgentCliSignOutWindow? OpenSignOutConfirmation { get; private set; }

    private async Task<bool> ConfirmSignOutAsync(AgentCliSignOutPrompt prompt)
    {
        var dialog = new AgentCliSignOutWindow { DataContext = prompt };
        OpenSignOutConfirmation = dialog;
        try
        {
            return TopLevel.GetTopLevel(this) is Window owner &&
                await dialog.ShowDialog<bool>(owner) && dialog.Confirmed;
        }
        finally
        {
            OpenSignOutConfirmation = null;
            // After the command settles (it is still running while the dialog is open), focus returns to Sign out when
            // it is still available, otherwise to Test connection.
            Dispatcher.UIThread.Post(() => (SignOutButton.IsEffectivelyEnabled ? SignOutButton : TestConnectionButton).Focus(),
                DispatcherPriority.Background);
        }
    }

    private async void CopyManualCommand(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (DataContext is AgentSettingsViewModel { ManualCommand: { Length: > 0 } command } && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
            {
                await clipboard.SetTextAsync(command);
            }
        }
        catch (Exception)
        {
            // The command stays visible and selectable in the read-only box; copying is a convenience.
        }
    }

    private async void OpenPermissions(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not PreferencesWindow owner ||
            DataContext is not AgentSettingsViewModel { SelectedProvider: { } selected } model) return;
        try
        {
            var permissions = owner.Model.Workspace.CreateProviderPermissions(selected);
            var dialog = new AgentPermissionsWindow
            {
                DataContext = permissions, Width = Math.Min(700, owner.Bounds.Width - 32),
                Height = Math.Min(720, owner.Bounds.Height - 32)
            };
            await dialog.ShowDialog(owner);
        }
        catch (Exception)
        {
            model.StatusText = LocalizationViewModel.Current.Resolve("agentPermissionsUnavailable");
            model.IsStatusError = true;
        }
        finally { PermissionsButton.Focus(); }
    }
}
