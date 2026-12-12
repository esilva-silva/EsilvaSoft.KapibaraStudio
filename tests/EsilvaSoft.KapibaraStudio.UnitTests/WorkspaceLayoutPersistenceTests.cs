using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>Layout kept between runs: sidebar, result presentation, agent panel width and window size.</summary>
[TestFixture, Category("Unit")]
public sealed class WorkspaceLayoutPersistenceTests
{
    private static readonly string Folder = SyntheticPaths.Combine("layout-workspace");

    [TestCase("Connections")]
    [TestCase("Files")]
    public async Task RestoredSidebarIsKeptEvenWhenTheSavedFolderIsReopened(string sidebar)
    {
        using var context = new WorkspaceTestContext();
        await context.Repository.SaveSessionAsync(new WorkspaceSession { WorkspaceRootPath = Folder, ActiveSidebar = sidebar });
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, workspaceFiles: new EmptyFiles());
        await vm.InitializeAsync();
        Assert.Multiple(() =>
        {
            Assert.That(vm.WorkspaceRootPath, Is.EqualTo(Folder));
            Assert.That(vm.SelectedSidebar, Is.EqualTo(sidebar));
        });
    }

    [Test]
    public async Task OpeningAFolderExplicitlyStillShowsFiles()
    {
        using var context = new WorkspaceTestContext();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, workspaceFiles: new EmptyFiles());
        await vm.InitializeAsync();
        Assert.That(vm.SelectedSidebar, Is.EqualTo("Connections"));
        await vm.SetWorkspaceFolderAsync(Folder);
        Assert.That(vm.SelectedSidebar, Is.EqualTo("Files"));
    }

    [Test]
    public async Task ChosenResultViewIsSavedAndUsedByRestoredAndNewTabs()
    {
        using var context = new WorkspaceTestContext();
        using (var vm = new WorkspaceViewModel(context.Workspace, context.Repository))
        {
            await vm.InitializeAsync();
            var first = vm.ActiveTab!;
            first.Text = "db.getCollection(\"clientes\").find({})";
            var other = NewTab(vm);
            first.IsTreeResultView = true;
            var next = NewTab(vm);
            Assert.Multiple(() =>
            {
                Assert.That(vm.ResultView, Is.EqualTo(ResultViewMode.Tree));
                Assert.That(other.ResultView, Is.EqualTo(ResultViewMode.Json), "Open tabs keep their own choice.");
                Assert.That(next.ResultView, Is.EqualTo(ResultViewMode.Tree));
            });
            await vm.SaveSessionAsync();
        }

        Assert.That((await context.Repository.LoadSessionAsync()).Preferences.ResultView, Is.EqualTo(ResultViewPreference.Tree));
        using (var restored = new WorkspaceViewModel(context.Workspace, context.Repository))
        {
            await restored.InitializeAsync();
            Assert.That(restored.Tabs, Is.Not.Empty);
            Assert.That(restored.Tabs.Select(tab => tab.ResultView), Is.All.EqualTo(ResultViewMode.Tree));
            restored.ActiveTab!.IsJsonResultView = true;
            await restored.SaveSessionAsync();
        }

        Assert.That((await context.Repository.LoadSessionAsync()).Preferences.ResultView, Is.Null, "JSON is the default and is not written.");
    }

    [Test]
    public async Task AgentPanelWidthAndWindowSizeSurviveAReopenAndTheChatKeepsTheWidth()
    {
        using var context = new WorkspaceTestContext();
        using (var vm = new WorkspaceViewModel(context.Workspace, context.Repository))
        {
            await vm.InitializeAsync();
            Assert.Multiple(() =>
            {
                Assert.That(vm.AgentPanelWidth, Is.Null);
                Assert.That(vm.WindowLayout, Is.Null);
            });
            vm.RecordAgentPanelWidth(431.6);
            vm.RecordWindowLayout(1280.4, 800, isMaximized: true);
            // Opening and closing the panel captures the chat preferences again; the width must stay.
            vm.IsAgentPanelOpen = true;
            vm.IsAgentPanelOpen = false;
            await vm.SaveSessionAsync();
        }

        var saved = (await context.Repository.LoadSessionAsync()).Preferences;
        Assert.Multiple(() =>
        {
            Assert.That(saved.AgentPanel?.PanelWidth, Is.EqualTo(432));
            Assert.That(saved.AgentPanel?.IsOpen, Is.False);
            Assert.That(saved.Window, Is.EqualTo(new WindowPreferences { Width = 1280, Height = 800, IsMaximized = true }));
        });

        using var restored = new WorkspaceViewModel(context.Workspace, context.Repository);
        WindowPreferences? announced = null;
        restored.WindowLayoutRestored += (_, _) => announced = restored.WindowLayout;
        await restored.InitializeAsync();
        Assert.Multiple(() =>
        {
            Assert.That(restored.AgentPanelWidth, Is.EqualTo(432));
            Assert.That(announced, Is.EqualTo(saved.Window));
        });
    }

    [Test]
    public void InvalidWindowOrResultViewValuesAreRefused()
    {
        foreach (var preferences in new[]
                 {
                     new WorkspacePreferences { Window = new WindowPreferences { Width = double.NaN, Height = 600 } },
                     new WorkspacePreferences { Window = new WindowPreferences { Width = 800, Height = 0 } },
                     new WorkspacePreferences { Window = new WindowPreferences { Width = 1e9, Height = 600 } },
                     new WorkspacePreferences { ResultView = "Table" },
                 })
        {
            Assert.Throws<InvalidDataException>(preferences.ValidateMetadata);
        }

        Assert.DoesNotThrow(new WorkspacePreferences
        {
            Window = new WindowPreferences { Width = 1440, Height = 900 },
            ResultView = ResultViewPreference.Tree,
        }.ValidateMetadata);
    }

    private static WorkspaceTabViewModel NewTab(WorkspaceViewModel vm)
    {
        vm.NewTabCommand.Execute(null);
        return vm.ActiveTab!;
    }

    private sealed class EmptyFiles : IWorkspaceFileService
    {
        public Task<IReadOnlyList<WorkspaceFileEntry>> ListAsync(string rootPath, string? relativeDirectory = null,
            CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkspaceFileEntry>>([]);
        public Task<string> CreateFileAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<string> CreateDirectoryAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<string> RenameAsync(string rootPath, string relativePath, string newName, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task MoveToTrashAsync(string rootPath, string relativePath, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
