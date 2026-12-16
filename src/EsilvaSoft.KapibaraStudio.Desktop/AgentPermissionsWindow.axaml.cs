using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class AgentPermissionsWindow : Window
{
    private readonly Dictionary<string, Vector> _offsets = new(StringComparer.Ordinal);

    public AgentPermissionsWindow()
    {
        InitializeComponent();
        // Same responsive rule as Preferences: the navigation narrows before the content does.
        SizeChanged += (_, _) => ArrangeForWidth();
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

    /// <summary>Narrow windows keep the category labels whole and move the footer status above the actions.</summary>
    private void ArrangeForWidth()
    {
        var narrow = Bounds.Width < 760;
        LayoutRoot.ColumnDefinitions[0].Width = new GridLength(narrow ? 200 : 220);
        Grid.SetColumnSpan(PermissionsStatus, narrow ? 2 : 1);
        Grid.SetRow(FooterButtons, narrow ? 1 : 0);
    }

    private void OnLocalizationChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(LocalizationViewModel.Language) && DataContext is AgentPermissionsViewModel vm)
            vm.RefreshLanguage();
    }

    /// <summary>Shows one category; each category keeps its own scroll position during the visit, as in Preferences.</summary>
    internal void Navigate(string section)
    {
        if (DataContext is not AgentPermissionsViewModel vm) return;
        _offsets[vm.SelectedSectionKey] = PageScroll.Offset;
        vm.SelectSection(section);
        PageScroll.Offset = _offsets.GetValueOrDefault(vm.SelectedSectionKey);
    }

    private void SelectSection(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: AgentPermissionsSectionItem item }) Navigate(item.Key);
    }

    private void CloseWindow(object? sender, RoutedEventArgs e) => Close();
}
