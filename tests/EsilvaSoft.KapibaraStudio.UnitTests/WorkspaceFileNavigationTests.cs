using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, Category("Unit")]
public sealed class WorkspaceFileNavigationTests
{
    [Test]
    public async Task CreateAndRenameFolderPreservesOpenTextAndDirtyState()
    {
        var directory = SyntheticPaths.Combine("synthetic-workspace");
        var texts = new MemoryTextFiles();
        {
            using var context = new WorkspaceTestContext(textFiles: texts);
            using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, workspaceFiles: new NavigationFiles(texts));
            await vm.InitializeAsync();
            await vm.SetWorkspaceFolderAsync(directory);
            await vm.CreateWorkspaceEntryAsync("nested", true, vm.WorkspaceFiles.Single());
            var folder = vm.WorkspaceFiles.Single().Children.Single();
            await vm.CreateWorkspaceEntryAsync("notes.txt", false, folder);
            var tab = vm.ActiveTab!;
            Assert.That((await texts.LoadAsync(tab.FilePath)).Content, Is.Empty);
            Assert.That(tab.Mode, Is.EqualTo("Texto"));
            Assert.That(tab.Profile, Is.Null);
            tab.Text = "unsaved draft";
            await vm.RenameWorkspaceNodeAsync(folder, "renamed");
            Assert.Multiple(() =>
            {
                Assert.That(tab.FilePath, Is.EqualTo(Path.Combine(directory, "renamed", "notes.txt")));
                Assert.That(tab.Text, Is.EqualTo("unsaved draft"));
                Assert.That(tab.IsDirty, Is.True);
                Assert.That(vm.IsFilesSidebar, Is.True);
            });
            vm.CloseWorkspaceFolder();
            Assert.That(vm.Tabs, Does.Contain(tab));
            Assert.That(tab.Text, Is.EqualTo("unsaved draft"));
        }
    }

    [Test]
    public async Task FailedOpenDoesNotAddOrActivateAnEmptyTab()
    {
        using var context = new WorkspaceTestContext();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository);
        await vm.InitializeAsync();
        var active = vm.ActiveTab;
        var count = vm.Tabs.Count;
        Assert.ThrowsAsync<FileNotFoundException>(() => vm.OpenTextFileAsync(SyntheticPaths.Combine(Guid.NewGuid() + ".txt")));
        Assert.That(vm.Tabs.Count, Is.EqualTo(count));
        Assert.That(vm.ActiveTab, Is.SameAs(active));
    }

    [Test]
    public async Task OldEnumerationCannotReplaceNewRootEvenWhenServiceIgnoresCancellation()
    {
        using var context = new WorkspaceTestContext();
        var files = new DelayedFiles();
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, workspaceFiles: files);
        await vm.InitializeAsync();
        var first = SyntheticPaths.Combine("first");
        var second = SyntheticPaths.Combine("second");
        var pending = vm.SetWorkspaceFolderAsync(first);
        await vm.SetWorkspaceFolderAsync(second);
        files.First.SetResult([new("stale.txt", Path.Combine(first, "stale.txt"), false)]);
        await pending;
        Assert.That(vm.WorkspaceRootPath, Is.EqualTo(second));
        Assert.That(vm.WorkspaceFiles.Single().FullPath, Is.EqualTo(second));
        Assert.That(vm.WorkspaceFiles.Single().Children, Is.Empty);
        Assert.That(files.FirstToken.IsCancellationRequested, Is.True);
    }

    [Test]
    public async Task SuccessfulTrashDetachesDescendantTabsWithoutDiscardingBuffers()
    {
        using var context = new WorkspaceTestContext();
        var files = new DelayedFiles { DelayFirst = false };
        using var vm = new WorkspaceViewModel(context.Workspace, context.Repository, workspaceFiles: files);
        await vm.InitializeAsync();
        var root = SyntheticPaths.Combine("workspace");
        await vm.SetWorkspaceFolderAsync(root);
        var tab = vm.ActiveTab!;
        tab.FilePath = Path.Combine(root, "nested", "draft.txt"); tab.Text = "preserved";
        await vm.DeleteWorkspaceNodeAsync(new(Path.Combine(root, "nested"), root));
        Assert.That(files.Trashed, Is.EqualTo("nested"));
        Assert.That(tab.FilePath, Is.Empty);
        Assert.That(tab.Text, Is.EqualTo("preserved"));
        Assert.That(tab.IsDirty, Is.True);
    }
}
