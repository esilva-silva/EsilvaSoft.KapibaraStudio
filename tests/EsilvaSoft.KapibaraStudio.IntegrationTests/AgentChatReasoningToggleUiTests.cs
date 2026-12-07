using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// KS-US07: o alternador de raciocínio do painel reflete o que o pacote local aceita. Um pacote que sempre raciocina
/// recusaria o pedido de desligar; a opção fica marcada, bloqueada e explicada, e o turno envia raciocínio ligado.
/// </summary>
[TestFixture, NonParallelizable, Category("Ui"), Category("Integration")]
public sealed class AgentChatReasoningToggleUiTests
{
    private static readonly ThemeVariant[] Themes = [ThemeVariant.Light, ThemeVariant.Dark];
    private static readonly int[] PanelWidths = [320, 380, 560];
    private static readonly double[] Scales = [1, 1.5, 2];
    private static readonly string[] ReasoningLabels =
        ["agentReasoningToggle", "agentReasoningBudget", "agentReasoningRetainToggle", "agentReasoningRetentionDays"];

    private static AgentProviderPresentation LocalAgent(bool canBeDisabled, bool defaultEnabled) =>
        new(LocalAgentProvider.Id, "IA local", AgentDataDestinationKind.Local, true, ["agente-local"],
            [AgentAuthenticationMethod.None], AgentProviderAuthState.NotRequired, SupportsToolCalling: true, SupportsTurnPlan: true,
            SupportsReasoning: true, ReasoningDefaultEnabled: defaultEnabled, ReasoningDefaultBudgetTokens: 1024,
            ReasoningMinimumBudgetTokens: 64, ReasoningMaximumBudgetTokens: 4096, ReasoningCanBeDisabled: canBeDisabled);

    [Test]
    public Task AnAlwaysReasoningPackageLocksTheToggleCheckedAndExplainsWhy()
        => HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            LocalizationViewModel.Current.Language = "pt-BR";
            var services = new AgentChatServices(new ChannelAgentRuntime(),
                new FakeAgentCatalog(LocalAgent(canBeDisabled: false, defaultEnabled: true)), new FakeAgentContextProvider());
            // Preferência salva com outro pacote: raciocínio desligado. Não pode valer para um pacote que sempre pensa.
            var saved = new AgentPanelPreferences
            {
                SelectedProviderId = LocalAgentProvider.Id,
                ReasoningByProvider = new(StringComparer.Ordinal) { [LocalAgentProvider.Id] = new AgentReasoningPreference(false, 512, false, 7) },
            };
            await using var chat = new AgentChatViewModel(services, new AgentChatTabFixture(), saved);
            await chat.Initialization;
            var panel = new AgentChatPanel { DataContext = chat };
            var window = new Window { Content = panel, Width = 380, Height = 820 };
            window.Show();
            try
            {
                var toggle = panel.FindControl<CheckBox>("ReasoningToggle")!;
                foreach (var theme in Themes)
                {
                    Avalonia.Application.Current!.RequestedThemeVariant = theme;
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    var directory = UiEvidenceDirectory.Current();
                    Directory.CreateDirectory(directory);
                    using var frame = window.CaptureRenderedFrame();
                    Assert.That(frame, Is.Not.Null);
                    frame!.Save(Path.Combine(directory, $"agent-reasoning-always-on-{theme}-380.png"), new PngBitmapEncoderOptions());
                }
                Assert.Multiple(() =>
                {
                    Assert.That(chat.IsReasoningOptionVisible, Is.True, "A opção continua visível: não se esconde o que está indisponível.");
                    Assert.That(chat.IsReasoningAlwaysOn, Is.True);
                    Assert.That(chat.ReasoningEnabled, Is.True, "A preferência antiga não desliga o raciocínio deste pacote.");
                    Assert.That(toggle.IsVisible, Is.True);
                    Assert.That(toggle.IsChecked, Is.True);
                    Assert.That(toggle.IsEnabled, Is.False);
                    Assert.That(ToolTip.GetTip(toggle), Is.EqualTo(LocalizationViewModel.Current.Resolve("agentReasoningAlwaysOn")));
                    Assert.That(ToolTip.GetShowOnDisabled(toggle), Is.True, "A explicação aparece mesmo com o controle bloqueado.");
                    Assert.That(chat.ReasoningBudgets, Does.Contain(1024).And.Contain(64).And.Contain(4096), "O orçamento continua ajustável.");
                });
            }
            finally
            {
                window.Close();
                Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
            return true;
        }, CancellationToken.None);

    [Test]
    public Task APackageThatCanStopReasoningKeepsTheToggleFreeAndHonoursTheSavedChoice()
        => HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            LocalizationViewModel.Current.Language = "pt-BR";
            var services = new AgentChatServices(new ChannelAgentRuntime(),
                new FakeAgentCatalog(LocalAgent(canBeDisabled: true, defaultEnabled: true)), new FakeAgentContextProvider());
            var saved = new AgentPanelPreferences
            {
                SelectedProviderId = LocalAgentProvider.Id,
                ReasoningByProvider = new(StringComparer.Ordinal) { [LocalAgentProvider.Id] = new AgentReasoningPreference(false, 512, false, 7) },
            };
            await using var chat = new AgentChatViewModel(services, new AgentChatTabFixture(), saved);
            await chat.Initialization;
            var panel = new AgentChatPanel { DataContext = chat };
            var window = new Window { Content = panel, Width = 380, Height = 820 };
            window.Show();
            try
            {
                var toggle = panel.FindControl<CheckBox>("ReasoningToggle")!;
                Dispatcher.UIThread.RunJobs();
                Assert.Multiple(() =>
                {
                    Assert.That(chat.IsReasoningAlwaysOn, Is.False);
                    Assert.That(chat.ReasoningEnabled, Is.False, "A escolha salva de desligar é respeitada.");
                    Assert.That(toggle.IsEnabled, Is.True);
                    Assert.That(toggle.IsChecked, Is.False);
                    Assert.That(ToolTip.GetTip(toggle), Is.Null);
                });
            }
            finally
            {
                window.Close();
                Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
            return true;
        }, CancellationToken.None);

    [Test]
    public Task SwitchingToAProviderWithoutBudgetsKeepsThePreviousChoiceAndClearsTheSelector()
        => HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            var services = new AgentChatServices(new ChannelAgentRuntime(),
                new FakeAgentCatalog(LocalAgent(canBeDisabled: true, defaultEnabled: true),
                    FakeAgentCatalog.External("external", "Outro provedor")), new FakeAgentContextProvider());
            await using var chat = new AgentChatViewModel(services, new AgentChatTabFixture(), new AgentPanelPreferences
            {
                SelectedProviderId = LocalAgentProvider.Id
            });
            await chat.Initialization;
            var panel = new AgentChatPanel { DataContext = chat };
            var window = new Window { Content = panel, Width = 380, Height = 820 };
            window.Show();
            try
            {
                var budget = panel.FindControl<ComboBox>("ReasoningBudgetSelector")!;
                var local = chat.SelectedProvider;
                var external = chat.Providers.Single(provider => provider.ProviderId == "external");
                budget.SetCurrentValue(ComboBox.SelectedItemProperty, 2048);
                Dispatcher.UIThread.RunJobs();
                Assert.That(chat.SelectedReasoningBudget, Is.EqualTo(2048));

                chat.SelectedProvider = external;
                Dispatcher.UIThread.RunJobs();
                Assert.That(budget.SelectedItem, Is.Null);
                Assert.That(DataValidationErrors.GetHasErrors(budget), Is.False);

                chat.SelectedProvider = local;
                Dispatcher.UIThread.RunJobs();
                Assert.That(budget.SelectedItem, Is.EqualTo(2048));
                Assert.That(DataValidationErrors.GetHasErrors(budget), Is.False);
            }
            finally { window.Close(); }
            return true;
        }, CancellationToken.None);

    [TestCase("pt-BR")]
    [TestCase("en")]
    [TestCase("es")]
    [TestCase("zh-CN")]
    public Task ReasoningControlsFitTheComposerAtEveryPanelWidth(string language)
        => HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            var localization = LocalizationViewModel.Current;
            var previousLanguage = localization.Language;
            localization.Language = language;
            var services = new AgentChatServices(new ChannelAgentRuntime(),
                new FakeAgentCatalog(LocalAgent(canBeDisabled: true, defaultEnabled: true)), new FakeAgentContextProvider());
            await using var chat = new AgentChatViewModel(services, new AgentChatTabFixture(), new AgentPanelPreferences
            {
                SelectedProviderId = LocalAgentProvider.Id
            });
            await chat.Initialization;
            var panel = new AgentChatPanel { DataContext = chat };
            var window = new Window { Content = panel, Width = 320, Height = 820 };
            window.Show();
            try
            {
                var scroll = panel.FindControl<ScrollViewer>("ComposerDetailsScroll")!;
                var budget = panel.FindControl<ComboBox>("ReasoningBudgetSelector")!;
                var retention = panel.FindControl<ComboBox>("ReasoningRetentionSelector")!;
                var directory = UiEvidenceDirectory.Current();
                Directory.CreateDirectory(directory);

                foreach (var theme in Themes)
                foreach (var width in PanelWidths)
                foreach (var scale in Scales)
                {
                    Avalonia.Application.Current!.RequestedThemeVariant = theme;
                    window.Width = width;
                    window.SetRenderScaling(scale);
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();

                    using var frame = window.CaptureRenderedFrame();
                    Assert.That(frame, Is.Not.Null);
                    var sample = $"{language}-{theme}-{width}-{scale.ToString(CultureInfo.InvariantCulture)}";
                    frame!.Save(Path.Combine(directory, $"reasoning-layout-{sample}.png"), new PngBitmapEncoderOptions());

                    var labels = ReasoningLabels
                        .Select(key => panel.GetVisualDescendants().OfType<TextBlock>()
                            .Single(block => block.IsVisible && block.Text == localization.Resolve(key))).ToArray();
                    Assert.Multiple(() =>
                    {
                        foreach (var label in labels)
                        {
                            Assert.That(label.TextLayout.Width, Is.LessThanOrEqualTo(label.Bounds.Width + 1), $"{sample}: {label.Text}");
                            Assert.That(label.TextLayout.Height, Is.LessThanOrEqualTo(label.Bounds.Height + 1), $"{sample}: {label.Text}");
                        }
                        foreach (var control in labels.Cast<Control>().Concat([budget, retention]))
                        {
                            var origin = control.TranslatePoint(new Point(), scroll)!.Value;
                            Assert.That(origin.X, Is.GreaterThanOrEqualTo(-1), sample);
                            Assert.That(origin.X + control.Bounds.Width, Is.LessThanOrEqualTo(scroll.Viewport.Width + 1),
                                $"{sample}: {control.Name ?? (control as TextBlock)?.Text}");
                        }
                    });
                }

                window.Width = 320;
                window.Height = 620;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                retention.BringIntoView();
                Dispatcher.UIThread.RunJobs();
                var retentionOrigin = retention.TranslatePoint(new Point(), scroll)!.Value;
                Assert.That(retentionOrigin.Y, Is.GreaterThanOrEqualTo(-1));
                Assert.That(retentionOrigin.Y + retention.Bounds.Height, Is.LessThanOrEqualTo(scroll.Viewport.Height + 1));

                retention.SetCurrentValue(ComboBox.SelectedItemProperty, 30);
                Dispatcher.UIThread.RunJobs();
                Assert.That(chat.ReasoningRetentionDays, Is.EqualTo(30));
            }
            finally
            {
                window.Close();
                localization.Language = previousLanguage;
                Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
            return true;
        }, CancellationToken.None);
}
