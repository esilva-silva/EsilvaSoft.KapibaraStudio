using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Interactivity;
using Avalonia.Media;
using EsilvaSoft.KapibaraStudio.Desktop.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, NonParallelizable]
public sealed class MongoTextEditorImeTests
{
    private static readonly bool[] ExpectedCompositionStates = [true, true, false];
    private static readonly string[] ExpectedNotifications = ["visual", "cursor", "surrounding text", "selection", "reset", "input pane"];
    private static readonly bool[] ExpectedNativeCompositionStates = [true, false];

    [Test]
    public async Task NativeTextAreaSupportsPreeditWithoutEditingTheDocument()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiTestApp).Assembly);
        await session.Dispatch<bool>(() =>
        {
            var editor = new MongoTextEditor { Text = "db.", CaretIndex = 3 };
            var window = new Window { Content = editor };
            var states = new List<bool>();
            editor.ImeCompositionChanged += (_, composing) => states.Add(composing);
            window.Show();
            try
            {
                Assert.That(editor.TextArea.Focus(), Is.True);
                var request = new TextInputMethodClientRequestedEventArgs
                {
                    RoutedEvent = InputElement.TextInputMethodClientRequestedEvent
                };
                editor.TextArea.RaiseEvent(request);
                var client = request.Client!;

                Assert.That(client.SupportsPreedit, Is.True);
                client.SetPreeditText("你好", 1);
                Assert.That(editor.Document.Text, Is.EqualTo("db."));
                Assert.That(editor.CaretOffset, Is.EqualTo(3));

                client.SetPreeditText(null, null);
                Assert.That(editor.Document.Text, Is.EqualTo("db."));
                Assert.That(states, Is.EqualTo(ExpectedNativeCompositionStates));
                editor.IsReadOnly = true;
                Assert.That(client.SupportsPreedit, Is.False);
            }
            finally
            {
                window.Close();
            }
            return true;
        }, CancellationToken.None);
    }

    [Test]
    public async Task PublishesPreeditLifecycleAndForwardsPlatformCalls()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiTestApp).Assembly);
        await session.Dispatch<bool>(() =>
        {
            var editor = new MongoTextEditor();
            var inner = new FakeTextInputMethodClient();
            var states = new List<bool>();
            editor.ImeCompositionChanged += (_, composing) => states.Add(composing);
            var args = new TextInputMethodClientRequestedEventArgs
            {
                RoutedEvent = InputElement.TextInputMethodClientRequestedEvent,
                Client = inner
            };

            editor.RaiseEvent(args);
            Assert.That(args.Client, Is.Not.SameAs(inner), "O cliente exposto precisa observar o preedit mantendo o cliente nativo delegado.");
            args.Client.SetPreeditText("kana", 2);
            args.Client.SetPreeditText("かな", 2);
            args.Client.SetPreeditText("");

            Assert.That(inner.PreeditCalls, Is.EqualTo(3), "Todas as atualizações continuam chegando ao cliente do AvaloniaEdit.");
            Assert.That(states, Is.EqualTo(ExpectedCompositionStates));
            return true;
        }, CancellationToken.None);
    }

    [Test]
    public async Task ForwardsNativeClientNotificationsAndReleasesReplacedClient()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiTestApp).Assembly);
        await session.Dispatch<bool>(() =>
        {
            var editor = new MongoTextEditor();
            var inner = new FakeTextInputMethodClient();
            var client = RequestClient(inner);
            var notifications = new List<string>();
            client.TextViewVisualChanged += (_, _) => notifications.Add("visual");
            client.CursorRectangleChanged += (_, _) => notifications.Add("cursor");
            client.SurroundingTextChanged += (_, _) => notifications.Add("surrounding text");
            client.SelectionChanged += (_, _) => notifications.Add("selection");
            client.ResetRequested += (_, _) => notifications.Add("reset");
            client.InputPaneActivationRequested += (_, _) => notifications.Add("input pane");

            Assert.That(RequestClient(inner), Is.SameAs(client));
            inner.NotifyPlatform();
            Assert.That(notifications, Is.EqualTo(ExpectedNotifications));

            notifications.Clear();
            Assert.That(RequestClient(new FakeTextInputMethodClient()), Is.Not.SameAs(client));
            inner.NotifyPlatform();
            Assert.That(notifications, Is.Empty);
            return true;

            TextInputMethodClient RequestClient(TextInputMethodClient requested)
            {
                var args = new TextInputMethodClientRequestedEventArgs
                {
                    RoutedEvent = InputElement.TextInputMethodClientRequestedEvent,
                    Client = requested
                };
                editor.RaiseEvent(args);
                return args.Client!;
            }
        }, CancellationToken.None);
    }

    private sealed class FakeTextInputMethodClient : TextInputMethodClient
    {
        public int PreeditCalls { get; private set; }
        public override Visual TextViewVisual => new Visual();
        public override bool SupportsPreedit => true;
        public override bool SupportsSurroundingText => true;
        public override string SurroundingText => "";
        public override Rect CursorRectangle => default;
        public override TextSelection Selection { get; set; }
        public override void SetPreeditText(string? text) => PreeditCalls++;
        public override void SetPreeditText(string? text, int? cursor) => PreeditCalls++;
        public override void ExecuteContextMenuAction(ContextMenuAction action) { }

        public void NotifyPlatform()
        {
            RaiseTextViewVisualChanged();
            RaiseCursorRectangleChanged();
            RaiseSurroundingTextChanged();
            RaiseSelectionChanged();
            RequestReset();
            RaiseInputPaneActivationRequested();
        }
    }
}
