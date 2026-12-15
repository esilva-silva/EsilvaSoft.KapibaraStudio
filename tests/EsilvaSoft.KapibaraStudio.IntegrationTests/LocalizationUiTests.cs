using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("Integration")]
public sealed class LocalizationUiTests
{
    [Test]
    public async Task ConnectionChoiceExposesItsDisplayNameToAutomation()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch<bool>(async () =>
        {
            using var context = new WorkspaceTestContext();
            var profile = ConnectionProfile.Create("Leitura de estoque", "mongodb://fixture:27017/stock", "stock");
            await context.Workspace.SaveProfileAsync(profile);
            var model = new ConnectionsViewModel(context.Workspace);
            await model.Editor.LoadProfilesCommand.ExecutionTask!;
            var window = new ConnectionsWindow { DataContext = model };
            try
            {
                window.Show();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                var item = window.GetVisualDescendants().OfType<ListBoxItem>().Single(control =>
                    control.Content is ConnectionChoice choice && choice.Profile.Id == profile.Id);
                var peer = ControlAutomationPeer.CreatePeerForElement(item);
                Assert.That(peer?.GetName(), Is.EqualTo(profile.Name));
            }
            finally
            {
                window.Close();
            }
            return true;
        }, CancellationToken.None);
    }

    [Test]
    public async Task ConnectionsWindowReactsToGlobalLanguageChanges()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch<bool>(async () =>
        {
            using var context = new WorkspaceTestContext();
            using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
            await workspace.InitializeAsync();
            var window = new ConnectionsWindow(workspace);
            window.Show();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var evidenceDirectory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "ui-evidence", "localization");
            Directory.CreateDirectory(evidenceDirectory);
            var previousLanguage = LocalizationViewModel.Current.Language;
            var previousTheme = Avalonia.Application.Current!.RequestedThemeVariant;

            try
            {
                Assert.That(window.Title, Is.EqualTo("Conexões"));
                Assert.That(window.GetLogicalDescendants().OfType<Button>().Select(button => button.Content?.ToString()),
                    Does.Contain("Nova conexão"));

                LocalizationViewModel.Current.Language = "en";
                Dispatcher.UIThread.RunJobs();
                Assert.That(window.Title, Is.EqualTo("Connections"));
                Assert.That(window.GetLogicalDescendants().OfType<Button>().Select(button => button.Content?.ToString()),
                    Does.Contain("New connection"));

                LocalizationViewModel.Current.Language = "zh-CN";
                Dispatcher.UIThread.RunJobs();
                Assert.That(window.Title, Is.EqualTo("连接"));
                Assert.That(window.GetLogicalDescendants().OfType<Button>().Select(button => button.Content?.ToString()),
                    Does.Contain("新建连接"));

                LocalizationViewModel.Current.Language = "es";
                Dispatcher.UIThread.RunJobs();
                Assert.That(window.Title, Is.EqualTo("Conexiones"));
                Assert.That(window.GetLogicalDescendants().OfType<Button>().Select(button => button.Content?.ToString()),
                    Does.Contain("Nueva conexión"));

                foreach (var language in ApplicationLanguages.All.Select(language => language.Code))
                {
                    await context.Repository.SaveSessionAsync(new WorkspaceSession
                    {
                        Preferences = new WorkspacePreferences { Language = language }
                    });
                    LocalizationViewModel.Current.Language = language;
                    var renderWindow = new ConnectionsWindow(workspace);
                    renderWindow.Show();
                    foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                    {
                        Avalonia.Application.Current.RequestedThemeVariant = theme;
                        renderWindow.UpdateLayout();
                        Dispatcher.UIThread.RunJobs();
                        foreach (var button in renderWindow.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
                        {
                            Assert.That(button.Bounds.Width, Is.GreaterThan(0), $"{language}/{theme}: button width");
                            Assert.That(button.Bounds.Height, Is.GreaterThan(0), $"{language}/{theme}: button height");
                        }
                        using var frame = renderWindow.CaptureRenderedFrame();
                        Assert.That(frame, Is.Not.Null, $"{language}/{theme}: frame");
                        frame!.Save(Path.Combine(evidenceDirectory, $"connections-{language}-{theme}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                    }
                    renderWindow.Close();
                }
            }
            finally
            {
                LocalizationViewModel.Current.Language = previousLanguage;
                Avalonia.Application.Current.RequestedThemeVariant = previousTheme;
                window.Close();
            }

            return true;
        }, CancellationToken.None);
    }

    [Test]
    public async Task AdditionalWindowsRenderInAllLanguagesAndThemes()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch<bool>(async () =>
        {
            var evidenceDirectory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "ui-evidence", "localization");
            Directory.CreateDirectory(evidenceDirectory);
            var previousLanguage = LocalizationViewModel.Current.Language;
            var previousTheme = Avalonia.Application.Current!.RequestedThemeVariant;

            try
            {
                foreach (var language in ApplicationLanguages.All.Select(language => language.Code))
                {
                    using var languageContext = new WorkspaceTestContext();
                    await languageContext.Repository.SaveSessionAsync(new WorkspaceSession
                    {
                        Preferences = new WorkspacePreferences { Language = language }
                    });
                    LocalizationViewModel.Current.Language = language;
                    var mainWorkspaceModel = new WorkspaceViewModel(languageContext.Workspace, languageContext.Repository);
                    var mainWorkspaceWindow = new MainWindow { DataContext = mainWorkspaceModel };
                    // WorkspaceViewModel initializes the process-wide catalog from its default language.
                    // Restore the requested language before constructing the remaining view models so their
                    // initial status values are localized as well.
                    LocalizationViewModel.Current.Language = language;
                    var windows = new (string Name, Window Window)[]
                    {
                        ("environments", new EnvironmentsWindow { DataContext = new EnvironmentsViewModel(languageContext.Workspace) }),
                        ("history", new HistoryWindow { DataContext = new WorkspaceTabViewModel(languageContext.Workspace) }),
                        ("document-json", new DocumentJsonWindow { DataContext = new DocumentJsonViewModel(new ResultDocumentViewModel("{\"_id\":{\"$oid\":\"66e3bd5b3bc3f54c840d73ac\"},\"name\":\"CJK\"}", 0)) }),
                        ("mutation", new DocumentMutationWindow
                        {
                            DataContext = new DocumentMutationViewModel(languageContext.Workspace, ConnectionProfile.Create("Visual", "mongodb://localhost", "db"), "db", "collection",
                                new ResultDocumentViewModel("{\"_id\":{\"$oid\":\"66e3bd5b3bc3f54c840d73ac\"},\"name\":\"CJK\"}", 0), "Editar")
                        }),
                        ("autocomplete", PreferencesTestHost.Create(PreferencesSection.Autocomplete, CreateAutocompletePreferences())),
                        ("tools", new WorkspaceToolsWindow { DataContext = new MainWindowViewModel(languageContext.Workspace, autoLoadCollections: false) }),
                        ("main", mainWorkspaceWindow)
                    };
                    LocalizationViewModel.Current.Language = language;

                    foreach (var (name, window) in windows)
                    {
                        window.Show();
                        if (window is MainWindow { DataContext: WorkspaceViewModel workspaceModel } workspaceWindow)
                        {
                            await workspaceWindow.InitializationTask;
                            workspaceModel.Language = language;
                            LocalizationViewModel.Current.Language = language;
                        }
                        foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                        {
                            Avalonia.Application.Current.RequestedThemeVariant = theme;
                            window.UpdateLayout();
                            Dispatcher.UIThread.RunJobs();
                            var visibleButtons = window.GetVisualDescendants().OfType<Button>()
                                .Where(button => button.IsEffectivelyVisible && button.Bounds.Width > 0 && button.Bounds.Height > 0)
                                .ToArray();
                            Assert.That(visibleButtons, Is.Not.Empty, $"{name}/{language}/{theme}: visible buttons");
                            foreach (var button in visibleButtons)
                            {
                                Assert.That(button.Bounds.Width, Is.GreaterThan(0), $"{name}/{language}/{theme}: button width");
                                Assert.That(button.Bounds.Height, Is.GreaterThan(0), $"{name}/{language}/{theme}: button height");
                            }
                            using var frame = window.CaptureRenderedFrame();
                            Assert.That(frame, Is.Not.Null, $"{name}/{language}/{theme}: frame");
                            frame!.Save(Path.Combine(evidenceDirectory, $"{name}-{language}-{theme}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                        }
                        window.Close();
                        if (window.DataContext is IDisposable disposable) disposable.Dispose();
                    }
                }
            }
            finally
            {
                LocalizationViewModel.Current.Language = previousLanguage;
                Avalonia.Application.Current.RequestedThemeVariant = previousTheme;
            }

            return true;
        }, CancellationToken.None);
    }

    private static AutocompleteSettingsViewModel CreateAutocompletePreferences()
    {
        var preferences = new AutocompleteSettingsViewModel(new AutocompleteService(), catalog: null, _ => Task.CompletedTask);
        preferences.Load(new AutocompleteSettings());
        return preferences;
    }

    [Test]
    public async Task ThirdPartyLicensesWindowRendersBundledNoticesAcrossLanguagesAndThemes()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch<bool>(() =>
        {
            var previousLanguage = LocalizationViewModel.Current.Language;
            var previousTheme = Avalonia.Application.Current!.RequestedThemeVariant;
            var evidenceDirectory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "ui-evidence", "third-party-licenses");
            Directory.CreateDirectory(evidenceDirectory);

            try
            {
                foreach (var language in ApplicationLanguages.All.Select(language => language.Code))
                    foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                    {
                        LocalizationViewModel.Current.Language = language;
                        Avalonia.Application.Current.RequestedThemeVariant = theme;
                        var window = new ThirdPartyLicensesWindow { Width = 900, Height = 700 };
                        window.Show();
                        window.UpdateLayout();
                        Dispatcher.UIThread.RunJobs();

                        var noticeContent = window.FindControl<StackPanel>("NoticeContent")!;
                        var renderedText = string.Join('\n', noticeContent.GetLogicalDescendants().OfType<SelectableTextBlock>()
                            .Select(Avalonia.Automation.AutomationProperties.GetName));
                        Assert.That(renderedText, Does.Contain("Dependências do Console"));
                        Assert.That(renderedText, Does.Contain("MIT License"));
                        Assert.That(renderedText, Does.Contain("https://github.com"));
                        Assert.That(renderedText, Does.Not.Contain("# Dependências do Console"));
                        Assert.That(noticeContent.GetLogicalDescendants().OfType<Border>()
                            .Any(border => border.Classes.Contains("license-table-row")), Is.True);
                        Assert.That(noticeContent.GetLogicalDescendants().OfType<SelectableTextBlock>()
                            .SelectMany(block => block.Inlines ?? new Avalonia.Controls.Documents.InlineCollection())
                            .OfType<Avalonia.Controls.Documents.Run>()
                            .Any(run => run.Classes.Contains("markdown-link")), Is.True);

                        var close = window.FindControl<Button>("CloseButton")!;
                        Assert.That(close.Bounds.Width, Is.GreaterThan(0));
                        Assert.That(close.Bounds.Height, Is.GreaterThan(0));
                        using var frame = window.CaptureRenderedFrame();
                        Assert.That(frame, Is.Not.Null, $"{language}/{theme}: frame");
                        frame!.Save(Path.Combine(evidenceDirectory, $"third-party-licenses-{language}-{theme}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                        window.Close();
                    }
            }
            finally
            {
                LocalizationViewModel.Current.Language = previousLanguage;
                Avalonia.Application.Current.RequestedThemeVariant = previousTheme;
            }

            return true;
        }, CancellationToken.None);
    }

    [Test]
    public async Task OpenLicenseWindowUpdatesVisibleAndAccessibleLabelsWhenLanguageChanges()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            var localization = LocalizationViewModel.Current;
            var previousLanguage = localization.Language;
            var previousTheme = Avalonia.Application.Current!.RequestedThemeVariant;
            localization.Language = "pt-BR";
            var window = new ThirdPartyLicensesWindow { Width = 560, Height = 420 };
            window.Show();
            try
            {
                var content = window.FindControl<StackPanel>("NoticeContent")!;
                var scroll = content.GetVisualAncestors().OfType<ScrollViewer>().First();
                var title = window.FindControl<TextBlock>("TitleText")!;
                var description = window.FindControl<TextBlock>("DescriptionText")!;
                var closeText = window.FindControl<TextBlock>("CloseText")!;
                var close = window.FindControl<Button>("CloseButton")!;
                var original = string.Join('\n', content.GetLogicalDescendants().OfType<SelectableTextBlock>()
                    .Select(Avalonia.Automation.AutomationProperties.GetName));
                Assert.That(original, Does.Contain("MIT License").And.Contain("https://github.com"));
                Assert.That(window.Title, Is.EqualTo("Licenças e avisos de terceiros"));
                var cases = new (string Language, string Title, string Description, string Close)[]
                {
                    ("en", "Third-party licenses and notices", "Notices distributed with KapibaraStudio. Review the source links and license conditions before redistributing dependencies or derived works.", "Close"),
                    ("es", "Licencias y avisos de terceros", "Avisos distribuidos con KapibaraStudio. Revise las fuentes y condiciones de licencia antes de redistribuir dependencias u obras derivadas.", "Cerrar"),
                    ("zh-CN", "第三方许可证和声明", "随 KapibaraStudio 分发的声明。重新分发依赖项或衍生作品前，请查看来源链接和许可证条件。", "关闭"),
                    ("pt-BR", "Licenças e avisos de terceiros", "Avisos distribuídos com o KapibaraStudio. Consulte as fontes e condições das licenças antes de redistribuir dependências ou obras derivadas.", "Fechar")
                };
                var output = UiEvidenceDirectory.Current();
                Directory.CreateDirectory(output);
                foreach (var (language, expectedTitle, expectedDescription, expectedClose) in cases)
                {
                    localization.Language = language;
                    window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
                    Assert.Multiple(() =>
                    {
                        Assert.That(window.Title, Is.EqualTo(expectedTitle));
                        Assert.That(title.Text, Is.EqualTo(expectedTitle));
                        Assert.That(description.Text, Is.EqualTo(expectedDescription));
                        Assert.That(closeText.Text, Is.EqualTo(expectedClose));
                        Assert.That(Avalonia.Automation.AutomationProperties.GetName(scroll), Is.EqualTo(expectedTitle));
                        Assert.That(Avalonia.Automation.AutomationProperties.GetName(close), Is.EqualTo(expectedClose));
                        Assert.That(string.Join('\n', content.GetLogicalDescendants().OfType<SelectableTextBlock>()
                            .Select(Avalonia.Automation.AutomationProperties.GetName)), Is.EqualTo(original));
                    });
                    using var frame = window.CaptureRenderedFrame();
                    Assert.That(frame, Is.Not.Null);
                    frame!.Save(Path.Combine(output, $"oc-09-006-licenses-{language}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                }
                window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
                Assert.That(window.IsVisible, Is.False);
            }
            finally
            {
                if (window.IsVisible) window.Close();
                localization.Language = previousLanguage;
                Avalonia.Application.Current!.RequestedThemeVariant = previousTheme;
            }
            await Task.CompletedTask;
            return true;
        }, CancellationToken.None);
    }

}
