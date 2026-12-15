using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture]
public sealed class MainWindowViewModelConnectionSelectionTests
{
    [Test]
    public void ConnectionsSelectionUpdatesEditorCommandsAndNotifiesBindings()
    {
        using var context = new WorkspaceTestContext();
        var connections = new ConnectionsViewModel(context.Workspace);
        var profile = ConnectionProfile.Create("Sintético", "mongodb://fixture.test");
        connections.Editor.Profiles.Add(profile);
        var choice = connections.Choices.Single();
        connections.SelectedChoice = null;
        var edit = connections.Editor.EditSelectedProfileCommand;
        var delete = connections.Editor.DeleteSelectedProfileCommand;
        var editStates = new List<bool>();
        var deleteStates = new List<bool>();
        edit.CanExecuteChanged += (_, _) => editStates.Add(edit.CanExecute(null));
        delete.CanExecuteChanged += (_, _) => deleteStates.Add(delete.CanExecute(null));

        Assert.That(edit.CanExecute(null), Is.False);
        Assert.That(delete.CanExecute(null), Is.False);
        connections.SelectedChoice = choice;
        Assert.That(connections.Editor.SelectedProfile, Is.SameAs(profile));
        Assert.That(edit.CanExecute(null), Is.True);
        Assert.That(delete.CanExecute(null), Is.True);

        connections.SelectedChoice = null;
        Assert.That(connections.Editor.SelectedProfile, Is.Null);
        Assert.That(edit.CanExecute(null), Is.False);
        Assert.That(delete.CanExecute(null), Is.False);
        Assert.That(editStates, Does.Contain(true).And.Contain(false));
        Assert.That(deleteStates, Does.Contain(true).And.Contain(false));
    }
}
