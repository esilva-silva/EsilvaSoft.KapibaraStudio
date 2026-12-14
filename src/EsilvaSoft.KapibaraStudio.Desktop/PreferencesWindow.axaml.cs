using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class PreferencesWindow : Window
{
    private readonly Dictionary<PreferencesSection, UserControl> _pages = [];
    private readonly Dictionary<PreferencesSection, Vector> _offsets = [];
    private readonly DispatcherTimer _status = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private bool _allowClose;
    private bool _closing;
    private Control? _highlight;
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    internal PreferencesViewModel Model => (PreferencesViewModel)DataContext!;
    internal UserControl ActivePage => (UserControl)PageHost.Content!;

    public PreferencesWindow()
    {
        InitializeComponent();
        SizeChanged += (_, _) => LayoutRoot.ColumnDefinitions[0].Width = new GridLength(Bounds.Width < 980 ? 200 : 240);
        _status.Tick += (_, _) => Model.Local.RefreshStatus();
        Opened += (_, _) =>
        {
            Navigate(Model.Section);
            SearchBox.Focus();
        };
        Closed += (_, _) =>
        {
            _status.Stop();
            Model.Dispose();
        };
    }

    public PreferencesWindow(PreferencesViewModel model) : this() => DataContext = model;

    private UserControl CreatePage(PreferencesSection section) => section switch
    {
        PreferencesSection.General => new GeneralPage { DataContext = Model },
        PreferencesSection.Appearance => new AppearancePage { DataContext = Model.Workspace },
        PreferencesSection.Identifiers => new IdentifiersPage { DataContext = Model.Workspace },
        PreferencesSection.Autocomplete => new AutocompletePage { DataContext = Model.Local },
        PreferencesSection.LocalAgent => new LocalAgentPage { DataContext = Model.Local },
        PreferencesSection.Models => new ModelsPage { DataContext = Model.Local },
        PreferencesSection.Hardware => new HardwarePage { DataContext = Model.Local },
        PreferencesSection.Providers => new ProvidersPage { DataContext = Model.Providers },
        _ => throw new ArgumentOutOfRangeException(nameof(section))
    };

    private void SelectLink(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: PreferenceLink link }) Navigate(link.Section, link.Target);
    }

    internal void Navigate(PreferencesSection section, string? target = null)
    {
        if (PageHost.Content is not null) _offsets[Model.Section] = PageScroll.Offset;
        _highlight?.Classes.Remove("match");
        Model.Section = section;
        if (!_pages.TryGetValue(section, out var page)) _pages[section] = page = CreatePage(section);
        PageHost.Content = page;
        ProviderStatus.IsVisible = Model.IsProviders;
        if (Model.IsProviders) ProviderStatus.DataContext = Model.Providers;
        if (Model.IsModels) _status.Start(); else _status.Stop();
        _ = ActivateAsync();

        Dispatcher.UIThread.Post(() =>
        {
            if (!IsVisible || PageHost.Content != page) return;
            UpdateLayout();
            PageScroll.Offset = _offsets.GetValueOrDefault(section);
            if (target is null) return;
            if (Model.IsProviders && Model.Providers.IsIdle &&
                (target == "agentCopilotCliPathLabel" || Model.Search.Contains("Copilot", StringComparison.OrdinalIgnoreCase)) &&
                Model.Providers.Providers.FirstOrDefault(p => p.ProviderId == EsilvaSoft.KapibaraStudio.Application.Agents.AgentProviderIds.GitHubCopilotSubscription) is { } copilot)
            {
                Model.Providers.SelectedProvider = copilot;
                UpdateLayout();
            }
            var controls = page.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible);
            _highlight = target == "testModel" ? TestModel : controls.FirstOrDefault(c => Equals(c.Tag, target)) ??
                controls.FirstOrDefault(c => c is PreferenceRow or ListBox or TextBlock);
            _highlight?.Classes.Add("match");
            _highlight?.BringIntoView();
        }, DispatcherPriority.Loaded);
    }

    private async Task ActivateAsync()
    {
        try { await Model.ActivateAsync(); }
        catch (Exception ex) { Model.Local.OperationStatus = DesktopOperationErrorMessages.Describe(ex); }
    }

    private void ClearSearch(object? sender, RoutedEventArgs e)
    {
        Model.Search = "";
        _highlight?.Classes.Remove("match");
        SearchBox.Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (Model.HasSearch) ClearSearch(this, e);
            else Close();
        }
        else if (e.Key == Key.F && e.KeyModifiers == KeyModifiers.Control)
        {
            e.Handled = true;
            SearchBox.Focus();
            SearchBox.SelectAll();
        }
        else if (SearchBox.IsFocused && e.Key == Key.Enter && Model.Links is [var link, ..])
        {
            e.Handled = true;
            Navigate(link.Section, link.Target);
        }
    }

    private void CloseDialog(object? sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || _allowClose) return;
        if (!Model.SessionChanged && !Model.Local.HasPendingChanges && !Model.Local.ApplyCommand.IsRunning &&
            !Model.Local.TestCommand.IsRunning) return;
        e.Cancel = true;
        if (_closing) return;
        _closing = true;
        Dispatcher.UIThread.Post(() => _ = FinishAsync());
    }

    private async Task FinishAsync()
    {
        try
        {
            if (Model.Local.ApplyCommand.ExecutionTask is { IsCompleted: false } save) await save;
            if (Model.Local.TestCommand.ExecutionTask is { IsCompleted: false } test)
            {
                Model.Local.TestCommand.Cancel();
                await test;
            }
            var discard = false;
            if (Model.Local.HasPendingChanges)
            {
                var choice = await Dialogs.ChooseAsync(this, T("preferencesTitle"), T("prefAsk"),
                    T("save"), T("discard"), T("cancel"));
                if (choice == T("save"))
                {
                    await Model.Local.ApplyCommand.ExecuteAsync(null);
                    if (Model.Local.HasPendingChanges)
                    {
                        if (Model.Local.HasTokenBudgetError) Navigate(PreferencesSection.Hardware);
                        else if (!Model.IsLocal) Navigate(PreferencesSection.Autocomplete);
                        return;
                    }
                }
                else if (choice == T("discard")) discard = true;
                else return;
            }
            if (Model.SessionChanged)
            {
                await Task.WhenAll(Model.Workspace.IdentifierPreferences.ApplyTask, Model.Workspace.UuidPreferences.ApplyTask);
                await Model.Workspace.SaveSessionAsync();
            }
            if (discard) Model.Local.DiscardEdits();
            _allowClose = true;
            Close();
        }
        catch (Exception ex)
        {
            var choice = await Dialogs.ConfirmDestructiveAsync(this, T("preferencesNotSaved"),
                DesktopOperationErrorMessages.Describe(ex), T("close"), T("cancel"));
            if (choice == T("close"))
            {
                _allowClose = true;
                Close();
            }
        }
        finally { _closing = false; }
    }
}
