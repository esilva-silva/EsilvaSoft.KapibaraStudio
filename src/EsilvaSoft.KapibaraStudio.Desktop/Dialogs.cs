using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>
/// Owner-modal choice dialogs. Escape always closes without a choice (null).
/// Ordinary dialogs: the first choice is the main action (initial focus, Enter) and every choice has an underlined
/// letter that selects it without modifiers (or with Alt).
/// Destructive dialogs: no Enter default and no letters; Cancel (the last choice) keeps the initial focus, so only an
/// explicit click or Tab plus activation confirms.
/// </summary>
internal static class Dialogs
{
    public static Task<string?> ChooseAsync(Window owner, string title, string message, params string[] choices)
        => ShowChoiceAsync(owner, title, message, destructive: false, choices, CancellationToken.None);
    public static Task<string?> ChooseCancelableAsync(Window owner, string title, string message, CancellationToken cancellationToken, params string[] choices)
        => ShowChoiceAsync(owner, title, message, destructive: false, choices, cancellationToken);
    public static Task<string?> ConfirmDestructiveAsync(Window owner, string title, string message, params string[] choices)
        => ShowChoiceAsync(owner, title, message, destructive: true, choices, CancellationToken.None);
    public static Task<string?> ConfirmDestructiveCancelableAsync(Window owner, string title, string message, CancellationToken cancellationToken, params string[] choices)
        => ShowChoiceAsync(owner, title, message, destructive: true, choices, cancellationToken);

    public static async Task<string?> PromptAsync(Window owner, string title, string message, string initial)
    {
        var window = new Window { Title = title, Width = 460, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var stack = new StackPanel { Margin = new Thickness(20), Spacing = 12 };
        stack.Children.Add(new TextBlock { Text = message });
        var input = new TextBox { Text = initial, MinWidth = 360, AcceptsReturn = false };
        var ok = new Button { Content = "OK", IsDefault = true, Classes = { "primary" } };
        var cancel = new Button { Content = LocalizationViewModel.Current.Resolve("cancel") };
        ok.Click += (_, _) => window.Close(input.Text); cancel.Click += (_, _) => window.Close(null);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(cancel); buttons.Children.Add(ok); stack.Children.Add(input); stack.Children.Add(buttons); window.Content = stack;
        window.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; window.Close(null); }
            else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None) { e.Handled = true; window.Close(input.Text); }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        window.Opened += (_, _) => { input.Focus(); input.SelectAll(); };
        return await window.ShowDialog<string?>(owner);
    }

    private static async Task<string?> ShowChoiceAsync(Window owner, string title, string message, bool destructive, string[] choices, CancellationToken cancellationToken)
    {
        var window = new Window { Title = title, Width = 460, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var stack = new StackPanel { Margin = new Thickness(20), Spacing = 16 };
        stack.Children.Add(new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        var keys = destructive ? new char?[choices.Length] : DialogAccessKeys.Assign(choices);
        var shortcuts = new Dictionary<char, string>();
        for (var i = 0; i < choices.Length; i++)
        {
            var choice = choices[i];
            var button = new Button { Content = CreateLabel(choice, keys[i]) };
            AutomationProperties.SetName(button, choice);
            if (keys[i] is { } key)
            {
                shortcuts[key] = choice;
                AutomationProperties.SetAccessKey(button, key.ToString());
            }
            if (!destructive && i == 0) { button.IsDefault = true; button.Classes.Add("primary"); }
            button.Click += (_, _) => window.Close(choice);
            buttons.Children.Add(button);
        }
        stack.Children.Add(buttons); window.Content = stack;
        window.Opened += (_, _) => (destructive ? buttons.Children.LastOrDefault() : buttons.Children.FirstOrDefault())?.Focus(NavigationMethod.Tab);
        window.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; window.Close(null); return; }
            if ((e.KeyModifiers & ~KeyModifiers.Alt) != KeyModifiers.None || e.Key is < Key.A or > Key.Z) return;
            if (shortcuts.TryGetValue((char)('A' + (e.Key - Key.A)), out var selected)) { e.Handled = true; window.Close(selected); }
        };
        cancellationToken.ThrowIfCancellationRequested();
        var result = window.ShowDialog<string?>(owner);
        using var registration = cancellationToken.Register(() => Avalonia.Threading.Dispatcher.UIThread.Post(() => window.Close(null)));
        return await result;
    }

    private static TextBlock CreateLabel(string choice, char? key)
    {
        var index = key is null ? -1 : DialogAccessKeys.IndexOf(choice, key.Value);
        if (index < 0) return new TextBlock { Text = choice };
        var label = new TextBlock();
        if (index > 0) label.Inlines!.Add(new Run(choice[..index]));
        label.Inlines!.Add(new Underline { Inlines = { new Run(choice.Substring(index, 1)) } });
        if (index + 1 < choice.Length) label.Inlines.Add(new Run(choice[(index + 1)..]));
        return label;
    }
}
