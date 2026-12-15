using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("Integration")]
public sealed class WorkspaceLocalizationRenderingTests
{
    private static readonly double[] Scales = [1, 1.5, 2];
    private static readonly Size[] Sizes = [new(960, 620), new(1366, 768), new(1920, 1080)];

    [TestCase("pt-BR", "Conexões", "Arquivos", "Abrir pasta", "Trocar pasta", "Arquivos do workspace", "Abra uma pasta para começar.",
        "Sistema", "Execute para visualizar os resultados em Extended JSON.", "Concluído", "Carregando conexões locais — concluído", "Rascunhos locais atualizados")]
    [TestCase("en", "Connections", "Files", "Open folder", "Change folder", "Workspace files", "Open a folder to get started.",
        "System", "Press Run to view results in Extended JSON.", "Completed", "Loading local connections — completed", "Local drafts updated")]
    [TestCase("es", "Conexiones", "Archivos", "Abrir carpeta", "Cambiar carpeta", "Archivos del espacio de trabajo", "Abra una carpeta para empezar.",
        "Sistema", "Ejecute para ver los resultados en Extended JSON.", "Completado", "Cargando conexiones locales — completado", "Borradores locales actualizados")]
    [TestCase("zh-CN", "连接", "文件", "打开文件夹", "切换文件夹", "工作区文件", "打开文件夹以开始。",
        "跟随系统", "运行后可查看 Extended JSON 结果。", "已完成", "正在加载本地连接 — 已完成", "本地草稿已更新")]
    public async Task FilesNavigationLocalizesWithoutChangingTheScript(string language, string connections, string files,
        string openFolder, string changeFolder, string fileTree, string initialStatus,
        string systemTheme, string unexecuted, string operationState, string operationDescription, string draftStatus)
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            using var fixture = new SyntheticDirectory();
            using var context = new WorkspaceTestContext();
            using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, workspaceFiles: new LocalWorkspaceFileService());
            var window = new MainWindow { DataContext = workspace };
            window.Show();
            try
            {
                await window.InitializationTask;
                workspace.SelectedSidebar = "Files";
                var tab = workspace.ActiveTab!;
                const string script = "db.produtos.find({ preço: { $numberLong: '9007199254740993' } })";
                tab.Text = script;
                await workspace.SaveSessionAsync();
                // Complete the operation under Portuguese before changing the locale.
                await workspace.ReloadProfilesAsync();
                workspace.Language = language;
                window.UpdateLayout(); Dispatcher.UIThread.RunJobs();

                var sidebar = window.GetVisualDescendants().OfType<RadioButton>().Where(button => button.GroupName == "Sidebar").ToArray();
                var folderButton = window.FindControl<Button>("OpenWorkspaceFolderButton")!;
                var tree = window.FindControl<TreeView>("WorkspaceTree")!;
                var themePicker = window.FindControl<ComboBox>("ThemePicker")!;
                Assert.Multiple(() =>
                {
                    Assert.That(AutomationProperties.GetName(sidebar[0]), Is.EqualTo(connections));
                    Assert.That(AutomationProperties.GetName(sidebar[1]), Is.EqualTo(files));
                    Assert.That(folderButton.Content, Is.EqualTo(openFolder));
                    Assert.That(AutomationProperties.GetName(tree), Is.EqualTo(fileTree));
                    Assert.That(workspace.WorkspaceStatus, Is.EqualTo(initialStatus));
                    Assert.That(tab.Text, Is.EqualTo(script));
                    Assert.That(tab.Results, Is.EqualTo(unexecuted));
                    Assert.That(tab.ResultTreeStatus, Is.EqualTo(unexecuted));
                    Assert.That(workspace.Operations.State, Is.EqualTo(operationState));
                    Assert.That(workspace.Operations.Description, Is.EqualTo(operationDescription));
                    Assert.That(workspace.SessionStatus, Is.EqualTo(draftStatus));
                    Assert.That(themePicker.GetVisualDescendants().OfType<TextBlock>().Any(label => label.Text == systemTheme), Is.True);
                });

                themePicker.SelectedIndex = 2;
                await workspace.SaveSessionAsync();
                var saved = await context.Repository.LoadSessionAsync();
                Assert.That(saved.Preferences.Theme, Is.EqualTo("Escuro"));
                Assert.That(Avalonia.Application.Current!.RequestedThemeVariant, Is.EqualTo(ThemeVariant.Dark));
                themePicker.SelectedIndex = 0;

                await File.WriteAllTextAsync(Path.Combine(fixture.Path, "consulta.js"), script);
                await workspace.SetWorkspaceFolderAsync(fixture.Path);
                Assert.That(folderButton.Content, Is.EqualTo(changeFolder));

                var output = UiEvidenceDirectory.Current();
                Directory.CreateDirectory(output);
                foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                foreach (var size in Sizes)
                foreach (var scale in Scales)
                {
                    Avalonia.Application.Current!.RequestedThemeVariant = theme;
                    window.Width = size.Width;
                    window.Height = size.Height;
                    window.SetRenderScaling(scale);
                    window.UpdateLayout(); Dispatcher.UIThread.RunJobs();
                    var toolbar = (Grid)window.FindControl<Button>("ConnectionsButton")!.Parent!;
                    foreach (var control in toolbar.Children.OfType<Control>().Where(control => control.IsVisible))
                    {
                        var point = control.TranslatePoint(new Point(), window)!.Value;
                        Assert.That(point.X, Is.GreaterThanOrEqualTo(0));
                        Assert.That(point.X + control.Bounds.Width, Is.LessThanOrEqualTo(window.ClientSize.Width),
                            $"{language}, {theme}, {size} at {scale}: {control.Name ?? AutomationProperties.GetName(control)}");
                    }

                    using var frame = window.CaptureRenderedFrame();
                    Assert.That(frame, Is.Not.Null);
                    var file = $"files-{language}-{theme}-{size.Width}x{size.Height}-{scale.ToString(CultureInfo.InvariantCulture)}.png";
                    frame!.Save(Path.Combine(output, file), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                }
            }
            finally
            {
                workspace.Language = "pt-BR";
                window.Close();
            }
            return true;
        }, CancellationToken.None);
    }

    [Test]
    public async Task DisplayedQueryErrorChangesLanguageWithoutRepeatingExecution()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            using var context = new WorkspaceTestContext();
            using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
            var window = new MainWindow { DataContext = workspace, Width = 1366, Height = 768 };
            window.Show();
            var previousTheme = Avalonia.Application.Current!.RequestedThemeVariant;
            var previousLanguage = workspace.Language;
            try
            {
                await window.InitializationTask;
                previousLanguage = workspace.Language;
                workspace.Language = "pt-BR";
                var tab = workspace.ActiveTab!;
                const string text = """{"enabled":true}""";
                const string detail = "synthetic timeout [URI MongoDB protegida]";
                tab.Profile = ConnectionProfile.Create("Synthetic", "mongodb://fixture.test");
                tab.Database = "db";
                tab.Collection = "items";
                tab.Mode = "Consulta JSON";
                tab.Text = text;
                tab.IsConnected = true;

                var calls = 0;
                context.Mongo.Handler = (method, _) =>
                {
                    if (method != nameof(EsilvaSoft.KapibaraStudio.Application.IMongoWorkspaceService.QueryAsync))
                        throw new InvalidOperationException($"Unexpected synthetic call: {method}");
                    Interlocked.Increment(ref calls);
                    return Task.FromException<QueryPage>(new TimeoutException(
                        "synthetic timeout mongodb://fictional-user:fictional-password@fixture.test/?token=fictional-token"));
                };
                await tab.ExecuteCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(5));
                Assert.That(calls, Is.EqualTo(1));
                var execution = tab.LastAgentQueryExecution;
                Assert.That(execution?.ErrorCode, Is.EqualTo(nameof(TimeoutException)));

                var directory = UiEvidenceDirectory.Current();
                Directory.CreateDirectory(directory);
                foreach (var (language, name, category) in new[]
                {
                    ("pt-BR", "pt", "Tempo limite excedido"),
                    ("en", "en", "Timed out")
                })
                {
                    workspace.Language = language;
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    var expected = $"{category}: {detail}";
                    Assert.Multiple(() =>
                    {
                        Assert.That(window.GetVisualDescendants().OfType<TextBox>()
                            .Any(box => box.IsVisible && box.IsReadOnly && box.Text == expected), Is.True);
                        Assert.That(tab.Errors, Is.EqualTo(expected));
                        Assert.That(tab.Text, Is.EqualTo(text));
                        Assert.That(tab.ResultTabIndex, Is.EqualTo(2));
                        Assert.That(tab.LastAgentQueryExecution, Is.SameAs(execution));
                        Assert.That(calls, Is.EqualTo(1));
                    });
                    using var frame = window.CaptureRenderedFrame();
                    Assert.That(frame, Is.Not.Null);
                    frame!.Save(Path.Combine(directory, $"oc-06-008-query-error-{name}.png"), new PngBitmapEncoderOptions());
                }

                const string replacement = "Timed out: " + detail;
                tab.Errors = replacement;
                workspace.Language = "pt-BR";
                Assert.That(tab.Errors, Is.EqualTo(replacement));
                Assert.That(calls, Is.EqualTo(1));
            }
            finally
            {
                workspace.Language = previousLanguage;
                Avalonia.Application.Current!.RequestedThemeVariant = previousTheme;
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Test]
    public async Task FinishedQueryDescriptionRelocalizesWithoutReplacingTheTerminalRecord()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            using var context = new WorkspaceTestContext();
            using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
            var window = new MainWindow { DataContext = workspace, Width = 1366, Height = 768 };
            window.Show();
            var previousLanguage = workspace.Language;
            try
            {
                await window.InitializationTask.WaitAsync(TimeSpan.FromSeconds(5));
                previousLanguage = workspace.Language;
                workspace.Language = "pt-BR";
                var tab = workspace.ActiveTab!;
                var profile = ConnectionProfile.Create("Synthetic profile", "mongodb://fixture.test");
                tab.Profile = profile;
                tab.Database = "fixture_db";
                tab.Collection = "items";
                tab.Mode = "Consulta JSON";
                tab.Text = "{}";
                tab.IsConnected = true;
                var originalHandler = context.Mongo.Handler!;
                var calls = 0;
                context.Mongo.Handler = (method, args) =>
                {
                    if (method != nameof(EsilvaSoft.KapibaraStudio.Application.IMongoWorkspaceService.QueryAsync))
                        return originalHandler(method, args);
                    calls++;
                    return Task.FromException<QueryPage>(new TimeoutException("synthetic timeout"));
                };
                await tab.ExecuteCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(5));
                Dispatcher.UIThread.RunJobs();
                var terminal = workspace.Workspace.Operations.LastCompleted!;
                var execution = tab.LastAgentQueryExecution!;
                const string target = " — Synthetic profile › fixture_db";
                Assert.That(terminal.Description, Is.EqualTo("Falha na execução" + target));
                Assert.That(execution.ErrorCode, Is.EqualTo(nameof(TimeoutException)));

                var directory = UiEvidenceDirectory.Current();
                Directory.CreateDirectory(directory);
                foreach (var (culture, status) in new[]
                {
                    ("pt-BR", "Falha na execução"), ("en", "Execution failed"),
                    ("es", "Falló la ejecución"), ("zh-CN", "执行失败")
                })
                {
                    workspace.Language = culture;
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    Assert.Multiple(() =>
                    {
                        Assert.That(workspace.Operations.Description, Is.EqualTo(status + target), culture);
                        Assert.That(window.GetVisualDescendants().OfType<TextBlock>()
                            .Any(label => label.IsEffectivelyVisible && label.Text == status + target), Is.True, culture);
                        Assert.That(workspace.Workspace.Operations.LastCompleted, Is.SameAs(terminal));
                        Assert.That(tab.LastAgentQueryExecution, Is.SameAs(execution));
                        Assert.That((tab.Profile, tab.Database, tab.Collection, tab.Text, calls),
                            Is.EqualTo((profile, "fixture_db", "items", "{}", 1)));
                    });
                    using var image = window.CaptureRenderedFrame();
                    Assert.That(image, Is.Not.Null);
                    image!.Save(Path.Combine(directory, $"oc-09-005-terminal-{culture}.png"), new PngBitmapEncoderOptions());
                }
            }
            finally
            {
                workspace.Language = previousLanguage;
                window.Close();
            }
        }, CancellationToken.None);
    }

    [Test]
    public async Task OpenWorkspaceRelocalizesAutomaticAndPinnedRoutingWithoutChangingItsTarget()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            using var context = new WorkspaceTestContext();
            using var workspace = new WorkspaceViewModel(context.Workspace, context.Repository);
            var window = new MainWindow { DataContext = workspace, Width = 1366, Height = 768 };
            window.Show();
            var previousLanguage = workspace.Language;
            try
            {
                await window.InitializationTask.WaitAsync(TimeSpan.FromSeconds(5));
                previousLanguage = workspace.Language;
                workspace.Language = "pt-BR";
                var tab = workspace.ActiveTab!;
                const string host = "member.fixture.test:27017";
                var driver = ConnectionProfile.Create("Synthetic", "mongodb://fixture.test");
                var explicitTarget = driver with { TargetHost = host };
                var direct = driver with
                {
                    ConnectionString = $"mongodb://fake-user@{host}/?directConnection=true&appName=synthetic-canary"
                };
                tab.Database = "fixture_db";
                tab.Collection = "items";
                tab.Text = "db.items.find({})";
                tab.IsConnected = true;
                var originalHandler = context.Mongo.Handler!;
                var calls = 0;
                context.Mongo.Handler = (method, args) =>
                {
                    if (method == nameof(EsilvaSoft.KapibaraStudio.Application.IMongoWorkspaceService.QueryAsync)) calls++;
                    return originalHandler(method, args);
                };

                // These literal expectations also specify the new catalog values.
                var routing = new[]
                {
                    ("pt-BR", "Seleção automática do driver", "Instância explícita:", "Instância configurada na URI:"),
                    ("en", "Automatic driver selection", "Explicit instance:", "Instance configured in the URI:"),
                    ("es", "Selección automática del controlador", "Instancia explícita:", "Instancia configurada en la URI:"),
                    ("zh-CN", "驱动程序自动选择", "显式实例：", "URI 中配置的实例：")
                };
                foreach (var (profile, variant) in new[] { (driver, 0), (explicitTarget, 1), (direct, 2) })
                {
                    tab.Profile = profile;
                    foreach (var (culture, automatic, pinned, fromUri) in routing)
                    {
                        workspace.Language = culture;
                        var text = variant switch { 0 => automatic, 1 => pinned + " " + host, _ => fromUri + " " + host };
                        window.UpdateLayout();
                        Dispatcher.UIThread.RunJobs();
                        Assert.Multiple(() =>
                        {
                            Assert.That(tab.AccessHint, Does.EndWith(text), culture);
                            Assert.That(tab.AccessHint, Does.Not.Contain("fake-user").And.Not.Contain("synthetic-canary"));
                            Assert.That(window.GetVisualDescendants().OfType<TextBlock>()
                                .Any(label => label.IsEffectivelyVisible && label.Text == tab.AccessHint), Is.True, culture);
                            Assert.That(tab.Profile, Is.SameAs(profile));
                            Assert.That((tab.Database, tab.Collection, tab.Text, calls),
                                Is.EqualTo(("fixture_db", "items", "db.items.find({})", 0)));
                        });
                    }
                }
            }
            finally
            {
                workspace.Language = previousLanguage;
                window.Close();
            }
        }, CancellationToken.None);
    }
}
