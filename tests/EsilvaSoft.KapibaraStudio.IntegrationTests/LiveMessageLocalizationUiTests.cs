using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("Integration")]
public sealed class LiveMessageLocalizationUiTests
{
    private const string MissingKey = "missingLocalizationProbeOc02008";
    private const string MissingMarker = "[[" + MissingKey + "]]";
    private const string InvalidInput = "0";
    // Dimensões mínima, padrão e ampliada da janela de permissões, também usadas pela prova do campo de limite.
    private static readonly Size[] Sizes = [new(520, 500), new(700, 720), new(960, 760)];
    private static readonly double[] Scales = [1, 1.5, 2];
    private static readonly (string Language, string Title, string Field, string Error)[] Locales =
    [
        ("pt-BR", "Permissões do agente", "Máximo de chamadas de ferramentas por mensagem", "Informe um número inteiro positivo ou deixe vazio para não limitar."),
        ("en", "Agent permissions", "Maximum tool calls per message", "Enter a positive integer, or leave empty for no limit."),
        ("es", "Permisos del agente", "Máximo de llamadas a herramientas por mensaje", "Introduzca un entero positivo o deje vacío para no limitar."),
        ("zh-CN", "智能体权限", "每条消息的工具调用上限", "请输入正整数，或留空表示不限。")
    ];

    [Test]
    public async Task OpenErrorAndAccessibleFieldSwitchLanguageWhileUnknownKeyStaysVisible()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            var catalog = LocalizationViewModel.Current;
            var application = Avalonia.Application.Current!;
            var previousLanguage = catalog.Language;
            var previousTheme = application.RequestedThemeVariant;
            var output = UiEvidenceDirectory.Current();
            Directory.CreateDirectory(output);
            AgentPermissionsWindow? window = null;
            try
            {
                catalog.Language = Locales[0].Language;
                const string provider = AgentProviderIds.GitHubCopilotSubscription;
                var repository = new FakeAgentPermissionsRepository(AgentProviderPermissions.Default(provider));
                var model = new AgentPermissionsViewModel(repository, null, provider, "Copilot", null, [],
                    productToolsAvailable: true, clock: TimeProvider.System);
                window = new AgentPermissionsWindow { DataContext = model };
                var marker = new TextBlock { TextWrapping = TextWrapping.Wrap };
                using var markerText = marker.Bind(TextBlock.TextProperty, (Binding)new LocExtension(MissingKey).ProvideValue(null!));
                using var markerName = marker.Bind(AutomationProperties.NameProperty, (Binding)new LocExtension(MissingKey).ProvideValue(null!));
                var header = window.FindControl<StackPanel>("PermissionsHeader")!;
                header.Children.Add(marker);

                window.Show();
                await model.LoadTask;
                window.Navigate(AgentPermissionsViewModel.SectionTools);
                var budget = window.FindControl<StackPanel>("ToolCallBudgetControls")!;
                var fieldLabel = budget.Children.OfType<TextBlock>().First();
                var field = window.FindControl<TextBox>("ToolCallLimitBox")!;
                var error = window.FindControl<TextBlock>("ToolCallLimitError")!;
                var save = window.FindControl<Button>("SavePermissionsButton")!;
                field.Text = InvalidInput;
                BringMessageIntoView(window, budget);
                var fieldPeer = ControlAutomationPeer.CreatePeerForElement(field)!;
                Assert.That(error.Text, Is.EqualTo(Locales[0].Error), "A mensagem deve existir antes da troca de idioma.");
                Assert.That(error.IsEffectivelyVisible, Is.True);

                foreach (var (language, title, label, message) in Locales)
                {
                    catalog.Language = language;
                    foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                    foreach (var size in Sizes)
                    foreach (var scale in Scales)
                    {
                        application.RequestedThemeVariant = theme;
                        window.Width = size.Width;
                        window.Height = size.Height;
                        window.SetRenderScaling(scale);
                        BringMessageIntoView(window, budget);
                        var scenario = $"{language}-{theme}-{size.Width}x{size.Height}-{scale.ToString(CultureInfo.InvariantCulture)}";

                        Assert.Multiple(() =>
                        {
                            Assert.That(window.IsVisible, Is.True, scenario);
                            Assert.That(window.Title, Is.EqualTo(title), scenario);
                            Assert.That(fieldLabel.Text, Is.EqualTo(label), scenario);
                            Assert.That(AutomationProperties.GetName(field), Is.EqualTo(label), scenario);
                            Assert.That(fieldPeer.GetName(), Is.EqualTo(label), scenario);
                            Assert.That(error.Text, Is.EqualTo(message), scenario);
                            Assert.That(marker.Text, Is.EqualTo(MissingMarker), scenario);
                            Assert.That(AutomationProperties.GetName(marker), Is.EqualTo(MissingMarker), scenario);
                            Assert.That((field.Text, model.ToolCallLimitText), Is.EqualTo((InvalidInput, InvalidInput)), scenario);
                            Assert.That(model.IsToolCallLimitValid, Is.False, scenario);
                            Assert.That(save.IsEffectivelyEnabled, Is.False, scenario);
                            AssertTextFits(fieldLabel, scenario);
                            AssertTextFits(error, scenario);
                            AssertTextFits(marker, scenario);
                        });

                        using var frame = window.CaptureRenderedFrame();
                        Assert.That(frame, Is.Not.Null, scenario);
                        frame!.Save(Path.Combine(output, $"live-permission-error-{scenario}.png"), new PngBitmapEncoderOptions());
                    }
                }
                TestContext.Progress.WriteLine($"PNGs OC-02-008: {output}");
            }
            finally
            {
                window?.Close();
                catalog.Language = previousLanguage;
                application.RequestedThemeVariant = previousTheme;
            }
            return true;
        }, CancellationToken.None);
    }

    private static void BringMessageIntoView(Window window, Control budget)
    {
        window.UpdateLayout();
        budget.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static void AssertTextFits(TextBlock block, string scenario)
    {
        Assert.That(block.IsEffectivelyVisible, Is.True, scenario);
        Assert.That(block.Bounds.Width, Is.GreaterThan(0), scenario);
        Assert.That(block.Bounds.Height, Is.GreaterThan(0), scenario);
        Assert.That(block.TextLayout.Width, Is.LessThanOrEqualTo(block.Bounds.Width + 1), scenario);
        Assert.That(block.TextLayout.Height, Is.LessThanOrEqualTo(block.Bounds.Height + 1), scenario);
    }
}
