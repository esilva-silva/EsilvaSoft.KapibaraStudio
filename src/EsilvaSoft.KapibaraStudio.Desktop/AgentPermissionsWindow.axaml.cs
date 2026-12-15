using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class AgentPermissionsWindow : Window
{
    public AgentPermissionsWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } }, RoutingStrategies.Tunnel);
        Opened += async (_, _) =>
        {
            LocalizationViewModel.Current.PropertyChanged -= OnLocalizationChanged;
            LocalizationViewModel.Current.PropertyChanged += OnLocalizationChanged;
            if (DataContext is AgentPermissionsViewModel vm)
            {
                vm.RefreshLanguage();
                await vm.LoadTask;
            }
            Focus();
        };
        Closed += (_, _) => LocalizationViewModel.Current.PropertyChanged -= OnLocalizationChanged;
    }

    private void OnLocalizationChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(LocalizationViewModel.Language) && DataContext is AgentPermissionsViewModel vm)
            vm.RefreshLanguage();
    }

    private void CloseWindow(object? sender, RoutedEventArgs e) => Close();
}
