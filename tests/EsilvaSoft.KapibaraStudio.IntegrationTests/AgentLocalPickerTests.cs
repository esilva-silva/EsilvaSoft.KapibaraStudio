using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("Ui"), Category("Integration")]
public sealed class AgentLocalPickerTests
{
    private static readonly int[] Widths = [320, 380, 560];
    private const string Initial = "KapiCoder-Mongo-Agent-B-ONNX-dml-fp16";
    private sealed class Packages : ILocalModelCatalog
    {
        public string DefaultDirectory => "models";
        public List<string> Folders { get; } = [Initial, AgentModelProfiles.Nano.InstallFolderName,
            AgentModelProfiles.Lite.InstallFolderName, AgentModelProfiles.StandardFp16.InstallFolderName, "autocomplete"];

        private static LocalModelValidation Package(string folder)
        {
            var model = LocalAgentScript.AgentModel() with { Name = folder, Id = folder, Path = Path.Combine("models", folder) };
            if (folder == "autocomplete") model = model with { Capabilities = LocalModelCapabilities.Autocomplete };
            return new(model, new(LocalModelState.Available, "ok"));
        }
        public Task<IReadOnlyList<LocalModelValidation>> DiscoverAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LocalModelValidation>>(Folders.Select(Package).ToArray());
        public Task<LocalModelValidation> ValidateAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult(Package(Path.GetFileName(path)));
    }

    [Test, Explicit("Requer os pacotes locais em KAPI_AGENT_MODEL e DirectML."), Category("LocalModelIntegration")]
    public Task InstalledPackagesAreRoutedByFolderWithoutLoadingWeights() =>
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            var path = Environment.GetEnvironmentVariable("KAPI_AGENT_MODEL");
            if (string.IsNullOrEmpty(path)) Assert.Ignore("KAPI_AGENT_MODEL ausente.");
            var directory = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path!))!;
            var packages = new LocalModelCatalog(directory, fileAccess: new LocalModelFileAccess());
            await using var models = new LocalAiModelService(packages, () => throw new InvalidOperationException());
            var service = new AutocompleteService(models);
            var provider = new LocalAgentProvider(models, service, profiles: new LocalAgentProfileCoordinator(models,
                new DxgiGpuMemoryBudgetProbe(), new SystemMemoryProbe()));
            var catalog = new DesktopAgentProviderCatalog(new AgentProviderCatalog([provider]));
            var preferences = new AutocompleteSettingsViewModel(service, packages, settings => service.ConfigureAsync(settings));
            preferences.Load(service.Settings);
            var installed = await preferences.DiscoverAgentPackagesAsync(CancellationToken.None);
            Assert.That(installed.Length, Is.GreaterThanOrEqualTo(2));
            await using var chat = new AgentChatViewModel(new AgentChatServices(new ChannelAgentRuntime(), catalog,
                new FakeAgentContextProvider()), new AgentChatTabFixture(), localSettings: preferences);
            await chat.Initialization;
            foreach (var package in installed)
            {
                Assert.That(chat.ModelChoices, Does.Contain(package.Title));
                chat.ModelChoice = package.Title;
                await chat.PackageChange;
                var availability = await provider.GetAvailabilityAsync();
                Assert.That(availability.IsAvailable, Is.True, availability.Reason.ToString());
                Assert.That(Path.GetFileName(availability.Model!.Path), Is.EqualTo(package.Reference));
                Assert.That(chat.SelectedModel, Is.EqualTo(package.Model!.Name));
                Assert.That(chat.SupportsReasoning, Is.EqualTo(availability.Capabilities.Reasoning));
                Assert.That(models.LoadedModel, Is.Null);
                TestContext.Progress.WriteLine(package.Reference);
            }
            return true;
        }, CancellationToken.None);

    [Test]
    public Task WorkspaceRestoresTheSavedAgentAndRollsBackFailedWrites() =>
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            using var context = new WorkspaceTestContext();
            var packages = new Packages();
            var service = new AutocompleteService();
            var provider = FakeAgentCatalog.Local(LocalAgentProvider.Id, "IA local");
            var factory = new AgentChatServicesFactory(() =>
                new(new ChannelAgentRuntime(), new FakeAgentCatalog(provider), new FakeAgentContextProvider()));
            using (var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, service, packages, agentChat: factory))
            {
                await workspace.InitializeAsync();
                workspace.IsAgentPanelOpen = true;
                var chat = workspace.ActiveAgentChat!;
                await chat.Initialization;
                chat.ModelChoice = chat.ModelChoices.Single(label => label.Contains("River", StringComparison.Ordinal));
                await chat.PackageChange;
                Assert.That(service.Settings.AgentProfile, Is.EqualTo("lite"));
            }
            using (var workspace = new WorkspaceViewModel(context.Workspace, context.Repository, modelCatalog: packages, agentChat: factory))
            {
                await workspace.InitializeAsync();
                Assert.That(workspace.AutocompletePreferences.ChatModel, Is.EqualTo(AgentModelProfiles.Lite.InstallFolderName));
                workspace.IsAgentPanelOpen = true;
                var chat = workspace.ActiveAgentChat!;
                await chat.Initialization;
                Assert.That(chat.ModelCaption, Is.EqualTo("Kapi River"));
            }
            using (var workspace = new WorkspaceViewModel(context.Workspace, new FailingSessionRepository(), service, packages, agentChat: factory))
            {
                await workspace.InitializeAsync();
                workspace.IsAgentPanelOpen = true;
                var chat = workspace.ActiveAgentChat!;
                await chat.Initialization;
                var previous = service.Settings;
                chat.ModelChoice = chat.ModelChoices.Single(label => label.Contains("River", StringComparison.Ordinal));
                await chat.PackageChange;
                Assert.That(service.Settings, Is.EqualTo(previous));
                Assert.That(chat.ModelNotice, Is.EqualTo(LocalizationViewModel.Current.Resolve("autocompleteNotSaved")));
            }
            return true;
        }, CancellationToken.None);

    [Test]
    public Task SelectorPersistsAndSwitchesSessionsWithoutLosingTheConversation() =>
        HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            LocalizationViewModel.Current.Language = "pt-BR";
            var packages = new Packages();
            var saved = new AutocompleteSettings { SelectedModel = "autocomplete", ChatModel = Initial };
            var service = new AutocompleteService();
            var runtime = new ChannelAgentRuntime();
            var provider = FakeAgentCatalog.Local(LocalAgentProvider.Id, "IA local");
            var catalog = new FakeAgentCatalog(provider with { Models = [Initial] });
            var services = new AgentChatServices(runtime, catalog, new FakeAgentContextProvider());
            var fail = false;
            TaskCompletionSource? gate = null;
            var preferences = new AutocompleteSettingsViewModel(service, packages, async next =>
            {
                if (gate is not null) await gate.Task;
                if (fail) throw new IOException();
                saved = next;
                catalog.Providers[0] = provider with { Models = [next.ChatModel] };
            });
            preferences.Load(saved);
            await using var chat = new AgentChatViewModel(services, new AgentChatTabFixture(), localSettings: preferences);
            await chat.Initialization;
            var panel = new AgentChatPanel { DataContext = chat };
            var window = new Window { Content = panel, Width = 380, Height = 820 };
            window.Show();
            try
            {
                Dispatcher.UIThread.RunJobs();
                var selector = panel.FindControl<ComboBox>("ModelSelector")!;
                Assert.That(selector.ItemCount, Is.EqualTo(5));
                Assert.That(selector.SelectedItem, Is.EqualTo(chat.ModelChoice));
                var nano = chat.ModelChoices.Single(label => label.Contains("Dew", StringComparison.Ordinal));
                var first = chat.ActiveConversation;
                chat.ComposerText = "primeira";
                var sending = chat.SendCommand.ExecuteAsync(null);
                Assert.That(selector.IsEnabled, Is.False);
                var message = AgentMessageId.New();
                runtime.Push(chat.ActiveTurnId, AgentEventKind.MessageDelta, "resposta", message: message);
                runtime.Push(chat.ActiveTurnId, AgentEventKind.TaskCompleted, outcome: AgentTurnOutcome.Completed);
                await sending.WaitAsync(TimeSpan.FromSeconds(5));
                chat.ComposerText = "rascunho";
                fail = true;
                selector.SetCurrentValue(ComboBox.SelectedItemProperty, nano);
                await chat.PackageChange;
                Dispatcher.UIThread.RunJobs();
                Assert.That(saved.ChatModel, Is.EqualTo(Initial));
                Assert.That(chat.ModelNotice, Is.Not.Empty);
                Assert.That(selector.SelectedItem, Is.EqualTo(chat.ModelChoice));
                fail = false;
                gate = new();
                selector.SetCurrentValue(ComboBox.SelectedItemProperty, nano);
                Assert.That(selector.IsEnabled, Is.False);
                Assert.That(chat.SendCommand.CanExecute(null), Is.False);
                gate.SetResult();
                await chat.PackageChange;
                Dispatcher.UIThread.RunJobs();
                Assert.That(saved.ChatModel, Is.EqualTo(AgentModelProfiles.Nano.InstallFolderName));
                Assert.That(saved.SelectedModel, Is.EqualTo("autocomplete"));
                Assert.That(saved.AgentProfile, Is.EqualTo("nano"));
                Assert.That(chat.ActiveConversation, Is.SameAs(first));
                Assert.That(chat.ComposerText, Is.EqualTo("rascunho"));
                Assert.That(selector.SelectedItem, Is.EqualTo(nano));
                Assert.That(ToolTip.GetTip(selector)?.ToString(), Does.Contain(nano));
                var directory = UiEvidenceDirectory.Current();
                Directory.CreateDirectory(directory);
                foreach (var width in Widths)
                {
                    Avalonia.Application.Current!.RequestedThemeVariant = width == 380 ? ThemeVariant.Light : ThemeVariant.Dark;
                    window.Width = width;
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    using var frame = window.CaptureRenderedFrame();
                    frame!.Save(Path.Combine(directory, $"local-picker-{width}.png"), new PngBitmapEncoderOptions());
                    Assert.That(selector.Bounds.Right, Is.LessThan(width));
                }
                foreach (var (language, scale) in new[] { ("en", 1.5), ("es", 2.0), ("zh-CN", 1.0) })
                {
                    LocalizationViewModel.Current.Language = language;
                    window.Width = 320;
                    window.SetRenderScaling(scale);
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    Assert.That(chat.ModelCaption, Is.EqualTo("Kapi Dew"));
                    Assert.That(chat.ModelNotice, Is.EqualTo(LocalizationViewModel.Current.Resolve("agentFixedModel")));
                    using var frame = window.CaptureRenderedFrame();
                    frame!.Save(Path.Combine(directory, $"local-picker-{language}.png"), new PngBitmapEncoderOptions());
                }
                LocalizationViewModel.Current.Language = "pt-BR";
                var next = chat.SendCommand.ExecuteAsync(null);
                runtime.Push(chat.ActiveTurnId, AgentEventKind.TaskCompleted, outcome: AgentTurnOutcome.Completed);
                await next.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.That(runtime.SessionOptions.Count, Is.EqualTo(2));
                Assert.That(runtime.SessionOptions.Last().ModelId, Is.EqualTo(saved.ChatModel));
                Assert.That(runtime.SessionOptions.Last().LocalHistory.Single(), Is.EqualTo(new LocalAgentExchange("primeira", "resposta")));
                await using var reopened = new AgentChatViewModel(services, new AgentChatTabFixture(), localSettings: preferences);
                await reopened.Initialization;
                Assert.That(reopened.ModelChoice, Is.EqualTo(nano));
                packages.Folders.Remove(saved.ChatModel);
                await chat.RefreshLocalModelsAsync();
                chat.ComposerText = "oi";
                Assert.That(chat.SendCommand.CanExecute(null), Is.False);
                Assert.That(chat.ModelChoice, Does.Contain(LocalizationViewModel.Current.Resolve("notFound")));
                selector.SetCurrentValue(ComboBox.SelectedItemProperty, chat.ModelChoices.Single(label => label.Contains("River", StringComparison.Ordinal)));
                Assert.That(saved.AgentProfile, Is.EqualTo("lite"));
                selector.SetCurrentValue(ComboBox.SelectedItemProperty, chat.ModelChoices.First());
                Assert.That(saved.AgentProfile, Is.Empty);
            }
            finally
            {
                LocalizationViewModel.Current.Language = "pt-BR";
                window.Close();
                Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
            return true;
        }, CancellationToken.None);
}
