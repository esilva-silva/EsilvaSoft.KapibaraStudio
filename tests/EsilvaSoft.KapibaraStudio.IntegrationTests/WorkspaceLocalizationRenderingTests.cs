using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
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
}
