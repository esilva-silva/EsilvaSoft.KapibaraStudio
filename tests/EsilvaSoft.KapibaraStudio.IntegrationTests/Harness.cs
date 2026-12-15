using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.UnitTests;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed record Harness(MainWindow Window, WorkspaceTabView View, MongoTextEditor Editor, WorkspaceTabViewModel Tab,
    ManualTimeProvider Clock)
{
    public Border AiPanel => View.FindControl<Border>("AiCompletionPanel")!;
    public TextBlock AiStatus => View.FindControl<TextBlock>("AiCompletionStatus")!;
    public TextBlock AiPreview => View.FindControl<TextBlock>("AiCompletionPreview")!;
    public Border AiIndicator => View.FindControl<Border>("AiCompletionIndicator")!;
    public Border ListPanel => View.FindControl<Border>("TraditionalCompletionPanel")!;
    public TextBlock ListStatus => View.FindControl<TextBlock>("TraditionalCompletionStatus")!;
    public ListBox List => View.FindControl<ListBox>("TraditionalCompletionList")!;

    /// <summary>
    /// Avança o atraso de 1 s do indicador ("Tempos" de ai-autocomplete.md) e processa o que ele agendou. O
    /// relógio é manual de propósito: um teste que dormisse um segundo de verdade seria lento e instável.
    /// </summary>
    public void ShowIndicator()
    {
        Clock.Advance(TimeSpan.FromSeconds(1));
        Dispatcher.UIThread.RunJobs();
    }

    public void PressAi() => Window.KeyPress(Key.OemSemicolon, RawInputModifiers.Control, PhysicalKey.Semicolon, ";");

    /// <summary>
    /// O que o Windows entrega no ABNT2: a tecla ";" fica na posição física do "/" americano e, com Ctrl, o
    /// <c>KeySymbol</c> vem nulo (ToUnicodeEx com Ctrl não traduz pontuação; Avalonia KeyInterop.GetKeySymbol).
    /// </summary>
    public void PressAbntCtrl(PhysicalKey physical) => Window.KeyPress(Key.OemQuestion, RawInputModifiers.Control, physical, null);
    public void Press(Key key, PhysicalKey physical) => Window.KeyPress(key, RawInputModifiers.None, physical, null);
}
