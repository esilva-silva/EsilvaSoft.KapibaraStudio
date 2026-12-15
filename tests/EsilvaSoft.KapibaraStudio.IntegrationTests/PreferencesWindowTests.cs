using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("Integration")]
public sealed class PreferencesWindowTests
{
    private static readonly double[] Scales = [1, 1.5, 2];
    private static readonly string[] Languages = ["pt-BR", "en", "es", "zh-CN"];
    private static Task<bool> Run(Func<Task> action) =>
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly)
            .Dispatch<bool>(async () => { await action(); return true; }, CancellationToken.None);

    [Test]
    public Task SearchNavigatesToSettingsWithoutOpeningChatOrReadingCredentials() => Run(async () =>
    {
        using var context = new WorkspaceTestContext();
        var credentials = new RecordingCredentialSetup();
        var catalog = new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local"), FakeAgentCatalog.External("ext", "External"));
        var services = new AgentChatServicesFactory(() => new(null, catalog, null, Credentials: credentials));
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, new CompletionServiceFake(), agentChat: services);
        await workspace.InitializeAsync();
        var window = new PreferencesWindow(new PreferencesViewModel(workspace));
        window.Show();
        var search = window.FindControl<TextBox>("SearchBox")!;
        foreach (var (term, section) in new (string, PreferencesSection)[]
        {
            ("UUID", PreferencesSection.Identifiers), ("GPU", PreferencesSection.Hardware),
            ("Copilot", PreferencesSection.Providers), ("FONTE", PreferencesSection.Appearance),
            ("tokens", PreferencesSection.Hardware), ("rascunhos", PreferencesSection.Appearance),
            ("aparencia", PreferencesSection.Appearance), ("schema", PreferencesSection.General)
        })
        {
            search.Text = term;
            Assert.That(window.Model.Links.Any(link => link.Section == section), Is.True, term);
        }
        search.Text = "xyz123";
        Assert.That(window.Model.NoMatches, Is.True);
        Assert.That(services.IsCreated, Is.False);
        search.Text = "uuid";
        search.Focus();
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.ActivePage, Is.TypeOf<IdentifiersPage>());
        Assert.That(window.ActivePage.GetVisualDescendants().OfType<UuidRepresentationPanel>().Single().Classes.Contains("match"), Is.True);
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Assert.That(window.IsVisible, Is.True);
        Assert.That(window.Model.Links, Has.Count.EqualTo(8));
        window.Navigate(PreferencesSection.Providers);
        Dispatcher.UIThread.RunJobs();
        Assert.That(workspace.IsAgentPanelOpen, Is.False);
        Assert.That(services.IsCreated, Is.True);
        Assert.That(credentials.Calls, Is.Zero);
        window.Model.Providers.SelectedProvider = window.Model.Providers.Providers[1];
        window.ActivePage.FindControl<Button>("PermissionsButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        var dialog = window.OwnedWindows.OfType<AgentPermissionsWindow>().Single();
        Assert.That(((AgentPermissionsViewModel)dialog.DataContext!).ProviderName, Is.EqualTo("External"));
        dialog.Close();
        window.Close();
        Assert.That(workspace.IsAgentPanelOpen, Is.False);
    });

    [Test]
    public Task SearchShortcutAndEscapePreservePendingEdits() => Run(async () =>
    {
        var local = new AutocompleteSettingsViewModel(new CompletionServiceFake(), null, _ => Task.CompletedTask);
        local.Load(new());
        var window = PreferencesTestHost.Create(PreferencesSection.Autocomplete, local);
        window.Show();
        local.DelayMilliseconds = 640;
        var search = window.FindControl<TextBox>("SearchBox")!;
        window.FindControl<Button>("CloseButton")!.Focus();

        window.KeyPress(Key.F, RawInputModifiers.Control, PhysicalKey.F, null);
        Assert.That(window.FocusManager!.GetFocusedElement(), Is.SameAs(search));
        search.Text = "uuid";
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Assert.That(window.IsVisible, Is.True);
        Assert.That(search.Text, Is.Empty);
        Assert.That(local.DelayMilliseconds, Is.EqualTo(640));

        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        Dispatcher.UIThread.RunJobs();
        var dialog = window.OwnedWindows.Single();
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        dialog.Closed += (_, _) => closed.TrySetResult();
        dialog.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.IsVisible, Is.True);
        Assert.That(window.Model.HasChanges, Is.True);
        Assert.That(local.DelayMilliseconds, Is.EqualTo(640));
        local.Load(new());
        window.Close();
    });

    [Test]
    public Task GeneralSettingsApplyImmediatelyAndPersistIndependentlyOfDiscardedLocalEdits() => Run(async () =>
    {
        using var context = new WorkspaceTestContext();
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, new CompletionServiceFake());
        await workspace.InitializeAsync();
        var originalLanguage = workspace.Language;
        var window = new PreferencesWindow(new PreferencesViewModel(workspace));
        try
        {
            window.Show();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var selectors = window.ActivePage.GetVisualDescendants().OfType<ComboBox>().ToArray();
            var theme = selectors.Single(combo => ReferenceEquals(combo.ItemsSource, workspace.ThemeOptions));
            var language = selectors.Single(combo => ReferenceEquals(combo.ItemsSource, workspace.Languages));
            theme.SelectedItem = workspace.ThemeOptions.Single(item => item.Code == "Escuro");
            language.SelectedItem = workspace.Languages.Single(item => item.Code == "en");
            Dispatcher.UIThread.RunJobs();
            Assert.That(workspace.Theme, Is.EqualTo("Escuro"));
            Assert.That(window.Model.Title, Is.EqualTo("General"));
            var learning = window.ActivePage.GetVisualDescendants().OfType<ToggleSwitch>().Single();
            Assert.That(AutomationProperties.GetName(learning), Is.EqualTo("Learn schema from query results"));
            Assert.That(learning.IsChecked, Is.True);
            learning.IsChecked = false;
            Assert.That(workspace.SchemaLearningEnabled, Is.False);
            Assert.That(window.Model.HasChanges, Is.False);
            window.Navigate(PreferencesSection.Appearance);
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            window.ActivePage.GetVisualDescendants().OfType<NumericUpDown>().Single().Value = 18;
            Assert.That(workspace.CodeFontSize, Is.EqualTo(18));
            window.Navigate(PreferencesSection.Autocomplete);
            var previousDelay = window.Model.Local.DelayMilliseconds;
            window.Model.Local.DelayMilliseconds = 740;
            window.Navigate(PreferencesSection.General);
            await ChooseOnClose(window, "discard");
            for (var i = 0; i < 100 && window.IsVisible; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(5); }
            Assert.That(window.IsVisible, Is.False);
            var restored = (await context.Repository.LoadSessionAsync()).Preferences;
            Assert.That(restored.Theme, Is.EqualTo("Escuro"));
            Assert.That(restored.Language, Is.EqualTo("en"));
            Assert.That(restored.SchemaLearningDisabled, Is.True);
            Assert.That(restored.CodeFontSize, Is.EqualTo(18));
            Assert.That(restored.Autocomplete!.DelayMilliseconds, Is.EqualTo(previousDelay));
        }
        finally
        {
            LocalizationViewModel.Current.Language = originalLanguage;
            if (window.IsVisible) window.Close();
        }
    });

    [Test]
    public Task AgentShortcutPreservesChatAndPerPageScroll() => Run(async () =>
    {
        using var context = new WorkspaceTestContext();
        var services = new AgentChatServicesFactory(() => new(new ChannelAgentRuntime(),
            new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local"), FakeAgentCatalog.External("ext", "External")),
            new FakeAgentContextProvider()));
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, new CompletionServiceFake(), agentChat: services);
        var main = new MainWindow { DataContext = workspace, Width = 960, Height = 620 };
        main.Show();
        await main.InitializationTask;
        workspace.IsAgentPanelOpen = true;
        var chat = workspace.ActiveAgentChat!;
        await chat.Initialization;
        chat.ComposerText = "Texto em edição";
        var current = chat.SelectedProvider!.ProviderId;
        chat.ConfigureCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var window = main.OwnedWindows.OfType<PreferencesWindow>().Single();
        Assert.That(window.Model.Section, Is.EqualTo(PreferencesSection.Providers));
        Assert.That(window.Model.Providers.SelectedProvider!.ProviderId, Is.EqualTo(current));
        window.Model.Providers.SelectedProvider = window.Model.Providers.Providers.Single(provider => provider.ProviderId != current);
        window.Navigate(PreferencesSection.Autocomplete);
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        var scroll = window.FindControl<ScrollViewer>("PageScroll")!;
        scroll.ScrollToEnd();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        var offset = scroll.Offset;
        Assert.That(offset.Y, Is.GreaterThan(0));
        window.Navigate(PreferencesSection.General);
        Dispatcher.UIThread.RunJobs();
        window.Navigate(PreferencesSection.Autocomplete);
        Dispatcher.UIThread.RunJobs();
        Assert.That(scroll.Offset.Y, Is.EqualTo(offset.Y).Within(1));
        window.Close();
        await Task.Delay(20);
        Dispatcher.UIThread.RunJobs();
        Assert.That(chat.SelectedProvider?.ProviderId, Is.EqualTo(current));
        Assert.That(chat.ComposerText, Is.EqualTo("Texto em edição"));
        Assert.That(main.AgentChatPanel.FindControl<Button>("ConfigureButton")!.IsFocused, Is.True);
        workspace.IsAgentPanelOpen = false;
        main.Close();
        for (var i = 0; i < 100 && main.IsVisible; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(5); }
    });

    [Test]
    public Task ClosingPreservesEditsOnFailureAndHonorsCancelDiscardAndSave() => Run(async () =>
    {
        var fail = true;
        AutocompleteSettings? saved = null;
        var local = new AutocompleteSettingsViewModel(new CompletionServiceFake(), null, value =>
        {
            if (fail) throw new IOException();
            saved = value;
            return Task.CompletedTask;
        });
        local.Load(new());
        var window = PreferencesTestHost.Create(PreferencesSection.Autocomplete, local);
        window.Show();
        local.DelayMilliseconds = 640;
        window.Navigate(PreferencesSection.General);
        Assert.That(window.Model.HasChanges, Is.True);
        Assert.That(window.Model.SessionChanged, Is.False, "Visiting General must not update the session.");
        await ChooseOnClose(window, "cancel");
        Assert.That(window.IsVisible && window.Model.HasChanges, Is.True);
        await ChooseOnClose(window, "save");
        Assert.That(window.IsVisible && window.Model.HasChanges, Is.True);
        Assert.That(local.OperationStatus, Is.EqualTo(LocalizationViewModel.Current.Resolve("autocompleteNotSaved")));
        Assert.That(local.DelayMilliseconds, Is.EqualTo(640));
        fail = false;
        await ChooseOnClose(window, "save");
        Assert.That(window.IsVisible, Is.False);
        Assert.That(saved?.DelayMilliseconds, Is.EqualTo(640));

        var next = PreferencesTestHost.Create(PreferencesSection.Autocomplete, local);
        next.Show();
        local.DelayMilliseconds = 810;
        await ChooseOnClose(next, "discard");
        Assert.That(next.IsVisible, Is.False);
        Assert.That(local.DelayMilliseconds, Is.EqualTo(640));
        Assert.That(saved?.DelayMilliseconds, Is.EqualTo(640));
    });

    private static async Task ChooseOnClose(PreferencesWindow window, string key)
    {
        window.Close();
        Dispatcher.UIThread.RunJobs();
        var dialog = window.OwnedWindows.Single();
        var label = LocalizationViewModel.Current.Resolve(key);
        dialog.GetVisualDescendants().OfType<Button>().Single(button => AutomationProperties.GetName(button) == label)
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(20);
        Dispatcher.UIThread.RunJobs();
    }

    [Test]
    public Task AllPagesRenderWithoutPendingChangesAcrossThemesLanguagesAndSizes() => Run(async () =>
    {
        var previousLanguage = LocalizationViewModel.Current.Language;
        var previousTheme = Avalonia.Application.Current!.RequestedThemeVariant;
        using var context = new WorkspaceTestContext();
        var services = new AgentChatServicesFactory(() => new(null,
            new FakeAgentCatalog(FakeAgentCatalog.Local("local", "KapiCoder"), FakeAgentCatalog.External("ext", "External")), null));
        using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, new CompletionServiceFake(), agentChat: services);
        await workspace.InitializeAsync();
        var window = new PreferencesWindow(new PreferencesViewModel(workspace));
        var directory = UiEvidenceDirectory.Current();
        Directory.CreateDirectory(directory);
        TestContext.Progress.WriteLine(directory);
        try
        {
            window.Show();
            foreach (var language in Languages)
            {
                workspace.Language = language;
                foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                {
                    Avalonia.Application.Current.RequestedThemeVariant = theme;
                    foreach (var size in new[] { new Size(960, 620), new Size(1366, 768), new Size(1920, 1080) })
                    foreach (var scale in Scales)
                    {
                        window.Width = Math.Min(size.Width - 40, 1120);
                        window.Height = Math.Min(size.Height - 40, 760);
                        window.SetRenderScaling(scale);
                        foreach (var section in Enum.GetValues<PreferencesSection>())
                        {
                            window.Navigate(section);
                            window.UpdateLayout();
                            Dispatcher.UIThread.RunJobs();
                            Assert.That(window.Model.Title, Does.Not.Contain("[["));
                            Assert.That(window.Model.HasChanges, Is.False, section.ToString());
                            var close = window.FindControl<Button>("CloseButton")!;
                            var bottom = close.TranslatePoint(new Point(close.Bounds.Width, close.Bounds.Height), window)!.Value;
                            Assert.That(bottom.X, Is.LessThanOrEqualTo(window.ClientSize.Width + .5));
                            Assert.That(bottom.Y, Is.LessThanOrEqualTo(window.ClientSize.Height + .5));
                            if (section is not (PreferencesSection.Appearance or PreferencesSection.General) &&
                                !(language == "pt-BR" && scale == 1 && size.Width != 1920)) continue;
                            using var frame = window.CaptureRenderedFrame();
                            frame!.Save(Path.Combine(directory, $"prefs-{section}-{language}-{theme}-{size.Width}-{scale * 100}.png"),
                                new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                        }
                    }
                }
            }
        }
        finally
        {
            window.SetRenderScaling(1);
            window.Close();
            await Task.Delay(20);
            Dispatcher.UIThread.RunJobs();
            Avalonia.Application.Current.RequestedThemeVariant = previousTheme;
            LocalizationViewModel.Current.Language = previousLanguage;
        }
    });
}
