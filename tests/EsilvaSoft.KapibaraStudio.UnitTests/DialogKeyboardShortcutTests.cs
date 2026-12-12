using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Desktop;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Teclado dos diálogos de escolha: Esc sempre cancela (null); nos diálogos comuns Enter aciona a primeira escolha e
/// cada botão tem uma letra; nos destrutivos nem Enter nem letras confirmam — o foco fica em Cancelar.
/// </summary>
[TestFixture, NonParallelizable]
public sealed class DialogKeyboardShortcutTests
{
    [Test]
    public void LettersFollowTheFirstFreeLetterIgnoringAccents()
    {
        Assert.That(DialogAccessKeys.Assign(["Salvar", "Descartar", "Cancelar"]), Is.EqualTo(new char?[] { 'S', 'D', 'C' }));
        Assert.That(DialogAccessKeys.Assign(["Save", "Discard", "Cancel"]), Is.EqualTo(new char?[] { 'S', 'D', 'C' }));
        Assert.That(DialogAccessKeys.Assign(["Éxito", "Enviar"]), Is.EqualTo(new char?[] { 'E', 'N' }));
        Assert.That(DialogAccessKeys.Assign(["Reiniciar agora", "Reabrir"]), Is.EqualTo(new char?[] { 'R', 'E' }));
        Assert.That(DialogAccessKeys.Assign(["保存", "取消"]), Is.EqualTo(new char?[] { null, null }));
        Assert.That(DialogAccessKeys.Assign(["A", "A"]), Is.EqualTo(new char?[] { 'A', null }));
    }

    [Test]
    public void UnderlinedPositionMatchesTheAssignedLetter()
    {
        Assert.That(DialogAccessKeys.IndexOf("Reiniciar agora", 'A'), Is.EqualTo(10));
        Assert.That(DialogAccessKeys.IndexOf("Enviar", 'N'), Is.EqualTo(1));
        Assert.That(DialogAccessKeys.IndexOf("Éxito", 'E'), Is.EqualTo(0));
    }

    [TestCase(Key.Enter, PhysicalKey.Enter, "\r", "Salvar")]
    [TestCase(Key.S, PhysicalKey.S, "s", "Salvar")]
    [TestCase(Key.D, PhysicalKey.D, "d", "Descartar")]
    [TestCase(Key.C, PhysicalKey.C, "c", "Cancelar")]
    [TestCase(Key.Escape, PhysicalKey.Escape, null, null)]
    [TestCase(Key.X, PhysicalKey.X, "x", "")]
    public Task OrdinaryDialogAnswersEnterLettersAndEscape(Key key, PhysicalKey physical, string? text, string? expected) =>
        OnUiAsync(async () =>
        {
            var (owner, dialog, result) = Open(o => Dialogs.ChooseAsync(o, "Fechar aba", "Salvar as alterações?", "Salvar", "Descartar", "Cancelar"));
            dialog.KeyPress(key, RawInputModifiers.None, physical, text);
            Dispatcher.UIThread.RunJobs();
            if (expected == "")
            {
                Assert.That(result.IsCompleted, Is.False, "letra sem botão não fecha o diálogo");
                dialog.Close();
                Dispatcher.UIThread.RunJobs();
            }
            else Assert.That(await result, Is.EqualTo(expected));
            owner.Close();
        });

    [Test]
    public Task AltLetterAlsoSelectsButCtrlLetterDoesNot() =>
        OnUiAsync(async () =>
        {
            var (owner, dialog, result) = Open(o => Dialogs.ChooseAsync(o, "t", "m", "Salvar", "Descartar", "Cancelar"));
            dialog.KeyPress(Key.D, RawInputModifiers.Control, PhysicalKey.D, null);
            Dispatcher.UIThread.RunJobs();
            Assert.That(result.IsCompleted, Is.False);
            dialog.KeyPress(Key.D, RawInputModifiers.Alt, PhysicalKey.D, null);
            Dispatcher.UIThread.RunJobs();
            Assert.That(await result, Is.EqualTo("Descartar"));
            owner.Close();
        });

    [TestCase(Key.Enter, PhysicalKey.Enter, "\r", "Cancelar")]
    [TestCase(Key.R, PhysicalKey.R, "r", "")]
    [TestCase(Key.C, PhysicalKey.C, "c", "")]
    [TestCase(Key.Escape, PhysicalKey.Escape, null, null)]
    public Task DestructiveDialogNeverConfirmsFromKeyboardShortcuts(Key key, PhysicalKey physical, string? text, string? expected) =>
        OnUiAsync(async () =>
        {
            var (owner, dialog, result) = Open(o => Dialogs.ConfirmDestructiveAsync(o, "Remover índice", "Remover?", "Remover", "Cancelar"));
            Assert.That(dialog.FocusManager?.GetFocusedElement(), Is.InstanceOf<Button>().With.Property(nameof(Button.IsDefault)).False);
            dialog.KeyPress(key, RawInputModifiers.None, physical, text);
            Dispatcher.UIThread.RunJobs();
            if (expected == "")
            {
                Assert.That(result.IsCompleted, Is.False, "letras não existem em diálogos destrutivos");
                dialog.Close();
                Dispatcher.UIThread.RunJobs();
                Assert.That(await result, Is.Null);
            }
            else Assert.That(await result, Is.EqualTo(expected));
            owner.Close();
        });

    [TestCase(Key.Enter, PhysicalKey.Enter, "\r", "nome.js")]
    [TestCase(Key.Escape, PhysicalKey.Escape, null, null)]
    public Task PromptAcceptsEnterAndCancelsWithEscape(Key key, PhysicalKey physical, string? text, string? expected) =>
        OnUiAsync(async () =>
        {
            var (owner, dialog, result) = Open(o => Dialogs.PromptAsync(o, "Renomear", "Novo nome", "nome.js"));
            dialog.KeyPress(key, RawInputModifiers.None, physical, text);
            Dispatcher.UIThread.RunJobs();
            Assert.That(await result, Is.EqualTo(expected));
            owner.Close();
        });

    private static (Window Owner, Window Dialog, Task<string?> Result) Open(Func<Window, Task<string?>> show)
    {
        var owner = new Window();
        owner.Show();
        var result = show(owner);
        Dispatcher.UIThread.RunJobs();
        var dialog = owner.OwnedWindows.Single();
        return (owner, dialog, result);
    }

    private static Task<bool> OnUiAsync(Func<Task> body) =>
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiTestApp).Assembly).Dispatch(async () =>
        {
            await body();
            return true;
        }, CancellationToken.None);
}
