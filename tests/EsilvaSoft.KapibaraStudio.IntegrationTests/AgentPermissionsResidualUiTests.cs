using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using NUnit.Framework;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class AgentPermissionsResidualUiTests
{
    private static readonly string[] BudgetLanguages = ["pt-BR", "en", "es", "zh-CN"];
    private static readonly Size[] BudgetSizes = [new(520, 500), new(700, 720), new(960, 760)];
    private static readonly double[] BudgetScales = [1.0, 1.5, 2.0];
    private static readonly string[] BudgetInputs = ["100", "", "0"];
    private static readonly string[] NativeToolNames = ["Read", "Glob", "Grep", "Bash", "WebSearch", "WebFetch"];
    private static readonly string[] SectionLanguages = ["pt-BR", "en"];
    private static readonly string[] BudgetTextNames = ["ToolCallLimitHelp", "ToolCallLimitError", "PermissionsStatus"];
    [Test, NonParallelizable]
    public async Task CopilotToolBudgetFieldRendersAcrossLocalesThemesSizesAndScales()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            try
            {
                foreach (var language in BudgetLanguages)
                {
                    LocalizationViewModel.Current.Language = language;
                    var repository = new PermissionsRepository
                    {
                        LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default(AgentProviderIds.GitHubCopilotSubscription)),
                    };
                    var vm = new AgentPermissionsViewModel(repository, null, AgentProviderIds.GitHubCopilotSubscription, "GitHub Copilot", @"D:\synthetic-workspace",
                        [], true, TimeProvider.System);
                    var window = new AgentPermissionsWindow { DataContext = vm };
                    window.Show();
                    await vm.LoadTask;
                    window.Navigate(AgentPermissionsViewModel.SectionTools);
                    var box = window.FindControl<TextBox>("ToolCallLimitBox")!;
                    try
                    {
                        foreach (var theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
                            foreach (var size in BudgetSizes)
                                foreach (var scale in BudgetScales)
                                    foreach (var input in BudgetInputs)
                                    {
                                        Avalonia.Application.Current!.RequestedThemeVariant = theme;
                                        window.Width = size.Width;
                                        window.Height = size.Height;
                                        window.SetRenderScaling(scale);
                                        box.Text = input;
                                        window.UpdateLayout();
                                        window.FindControl<StackPanel>("ToolCallBudgetControls")!.BringIntoView();
                                        Dispatcher.UIThread.RunJobs();
                                        window.UpdateLayout();
                                        Assert.That(box.Text, Is.EqualTo(input));
                                        Assert.That(vm.ToolCallLimitText, Is.EqualTo(input), "The field must update the permission editor through its two-way binding.");
                                        Assert.That(vm.IsToolCallLimitValid, Is.EqualTo(input != "0"));
                                        Assert.That(window.FindControl<Button>("SavePermissionsButton")!.IsEffectivelyEnabled, Is.EqualTo(input != "0"),
                                            "Command availability controls effective enablement, not the local IsEnabled value.");
                                        foreach (var textName in BudgetTextNames)
                                        {
                                            var block = window.FindControl<TextBlock>(textName)!;
                                            if (!block.IsVisible) continue;
                                            Assert.That(block.TextLayout.Width, Is.LessThanOrEqualTo(block.Bounds.Width + 1));
                                            Assert.That(block.TextLayout.Height, Is.LessThanOrEqualTo(block.Bounds.Height + 1));
                                        }
                                        Assert.That(Avalonia.Automation.AutomationProperties.GetName(box),
                                            Is.EqualTo(LocalizationViewModel.Current.Resolve("agentPermissionsToolCallLimit")));
                                        using var frame = window.CaptureRenderedFrame();
                                        var directory = UiEvidenceDirectory.Current();
                                        Directory.CreateDirectory(directory);
                                        var state = input.Length == 0 ? "unlimited" : input == "0" ? "invalid" : "default";
                                        frame!.Save(Path.Combine(directory, $"copilot-tool-budget-{language}-{theme}-{size.Width}x{size.Height}-{scale.ToString(System.Globalization.CultureInfo.InvariantCulture)}-{state}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                                    }
                    }
                    finally { window.Close(); }
                }
            }
            finally
            {
                LocalizationViewModel.Current.Language = "pt-BR";
                Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
            return true;
        }, CancellationToken.None);
    }

    [TestCase("100", 100)]
    [TestCase("7", 7)]
    [TestCase("", null)]
    [TestCase("   ", null)]
    public async Task ToolBudgetEditorSavesPositiveOrUnlimitedValues(string input, int? expected)
    {
        var repository = new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default(AgentProviderIds.GitHubCopilotSubscription)),
        };
        var vm = new AgentPermissionsViewModel(repository, null, AgentProviderIds.GitHubCopilotSubscription, "Copilot", null,
            [], true, TimeProvider.System);
        await vm.LoadTask;
        Assert.That(vm.ToolCallLimitText, Is.EqualTo("100"));
        vm.ToolCallLimitText = input;
        await vm.SaveCommand.ExecuteAsync(null);
        Assert.That(repository.Saved!.MaximumToolCallsPerTurn, Is.EqualTo(expected));
        repository.LoadResult = AgentPersistenceResult.Success(repository.Saved);
        var reopened = new AgentPermissionsViewModel(repository, null, AgentProviderIds.GitHubCopilotSubscription, "Copilot", null,
            [], true, TimeProvider.System);
        await reopened.LoadTask;
        Assert.That(reopened.ToolCallLimitText, Is.EqualTo(expected?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("1.5")]
    [TestCase("abc")]
    [TestCase("2147483648")]
    public async Task InvalidToolBudgetCannotSaveOtherPermissionChanges(string input)
    {
        var repository = new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default(AgentProviderIds.GitHubCopilotSubscription)),
        };
        var vm = new AgentPermissionsViewModel(repository, null, AgentProviderIds.GitHubCopilotSubscription, "Copilot", null,
            [], true, TimeProvider.System);
        await vm.LoadTask;
        vm.ToolCallLimitText = input;
        vm.ActiveFile = false;
        Assert.That(vm.CanSave, Is.False);
        await vm.SaveCommand.ExecuteAsync(null);
        Assert.That(repository.Saved, Is.Null);
        vm.ToolCallLimitText = "";
        Assert.That(vm.CanSave, Is.True);
        await vm.SaveCommand.ExecuteAsync(null);
        Assert.That(repository.Saved!.DataSending.ActiveFile, Is.False);
        Assert.That(repository.Saved.MaximumToolCallsPerTurn, Is.Null);
    }

    [Test]
    [NonParallelizable]
    public async Task PermissionsWindowRendersLocalizedSectionsInBothThemes()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            LocalizationViewModel.Current.Language = "pt-BR";
            foreach (var (providerId, providerName, prefix) in new[]
                     {
                         (AgentProviderIds.GitHubCopilotSubscription, "GitHub Copilot de teste", "agent-permissions"),
                         (AgentProviderIds.ClaudeCodeSubscription, "Claude (assinatura)", "agent-permissions-Claude"),
                     })
            {
                var repository = new PermissionsRepository
                {
                    LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default(providerId)),
                };
                var vm = new AgentPermissionsViewModel(repository, null, providerId, providerName, null,
                    [new(Guid.NewGuid(), "Produção"), new(Guid.NewGuid(), "Homologação")], productToolsAvailable: true, clock: TimeProvider.System);
                var window = new AgentPermissionsWindow { DataContext = vm, Width = 660, Height = 760 };
                window.Show();
                await vm.LoadTask;
                foreach (var (theme, name) in new[] { (ThemeVariant.Light, "Light"), (ThemeVariant.Dark, "Dark") })
                {
                    Avalonia.Application.Current!.RequestedThemeVariant = theme;
                    foreach (var (size, suffix) in new[] { (new Size(660, 760), "660x760"), (new Size(960, 760), "960x760") })
                    {
                        window.Width = size.Width;
                        window.Height = size.Height;
                        window.UpdateLayout();
                        Dispatcher.UIThread.RunJobs();
                        using var frame = window.CaptureRenderedFrame();
                        var directory = UiEvidenceDirectory.Current();
                        Directory.CreateDirectory(directory);
                        frame!.Save(Path.Combine(directory, $"{prefix}-{name}-{suffix}.png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                    }
                }
                window.Close();
            }
            Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            return true;
        }, CancellationToken.None);
    }

    [Test]
    public async Task LoadFailureKeepsPermissionEditorAndSaveFailClosedUntilRetrySucceeds()
    {
        var repository = new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.Unreadable),
        };
        var vm = Create(repository);

        await vm.LoadTask;

        Assert.That(vm.CanEdit, Is.False);
        Assert.That(vm.CanSave, Is.False);
        Assert.That(vm.CanRetryLoad, Is.True);
        Assert.That(vm.ActiveFile, Is.True, "defaults may be displayed, but the unreadable record cannot be edited or saved");
        await vm.SaveCommand.ExecuteAsync(null);
        Assert.That(repository.Saved, Is.Null);

        repository.LoadResult = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound);
        await vm.RetryLoadCommand.ExecuteAsync(null);

        Assert.That(vm.CanEdit, Is.True);
        Assert.That(vm.CanSave, Is.True);
        Assert.That(vm.CanRetryLoad, Is.False);
    }

    [Test]
    public async Task NotFoundEnablesEditingButDoesNotGrantConsent()
    {
        var vm = Create(new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound),
        });

        await vm.LoadTask;

        Assert.That(vm.CanEdit, Is.True);
        Assert.That(vm.CanSave, Is.True);
        Assert.That(vm.HasConsent, Is.False);
        Assert.That(vm.ShowMongoDocumentConsent, Is.False);
        Assert.That(vm.ShowNativeToolOptions, Is.True);
        Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Not.Contain(AgentProductToolNames.GetQueryResults));
        Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Not.Contain(AgentProductToolNames.GetQueryDiagnostics));
        Assert.That(vm.ProductToolsStatus, Does.Not.Contain(AgentProductToolNames.GetQueryResults));
        Assert.That(vm.ProductToolsStatus, Does.Not.Contain(AgentProductToolNames.GetQueryDiagnostics));
    }

    [Test]
    public async Task CopilotMongoDocumentConsentIsPersistedSeparately()
    {
        var repository = new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound),
        };
        var vm = new AgentPermissionsViewModel(repository, null, AgentProviderIds.GitHubCopilotSubscription,
            "GitHub Copilot", null, [], productToolsAvailable: true, clock: TimeProvider.System);

        await vm.LoadTask;
        Assert.That(vm.ShowMongoDocumentConsent, Is.True);
        Assert.That(vm.ShowNativeToolOptions, Is.False,
            "Copilot uses product registry tools and must not present unavailable native CLI permissions.");
        Assert.That(vm.MongoDocuments, Is.False);
        Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Contain(AgentProductToolNames.GetQueryResults));
        Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Contain(AgentProductToolNames.GetQueryDiagnostics));
        Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Not.Contain(AgentProductToolNames.GetCollectionSchema),
            "Copilot must not offer live sampling before its dedicated local-consent UI exists.");
        Assert.That(vm.ProductToolsStatus, Does.Contain(AgentProductToolNames.GetQueryResults));
        Assert.That(vm.ProductToolsStatus, Does.Contain(AgentProductToolNames.GetQueryDiagnostics));
        vm.MongoDocuments = true;
        await vm.SaveCommand.ExecuteAsync(null);

        Assert.That(repository.Saved!.DataSending.MongoDocuments, Is.True);
    }

    [Test]
    public async Task ClaudeCanOptIntoMongoDocumentToolsWithItsOwnProviderPermissions()
    {
        var repository = new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound),
        };
        var vm = new AgentPermissionsViewModel(repository, null, AgentProviderIds.ClaudeCodeSubscription,
            "Claude (assinatura)", null, [], productToolsAvailable: true, clock: TimeProvider.System);

        await vm.LoadTask;

        Assert.Multiple(() =>
        {
            Assert.That(vm.ShowMongoDocumentConsent, Is.True);
            Assert.That(vm.ShowNativeToolOptions, Is.True, "A allowlist nativa do Claude continua editável.");
            Assert.That(vm.MongoDocuments, Is.False, "Consentimento é opt-in e começa desligado.");
            Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Contain(AgentProductToolNames.GetQueryResults));
            Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Contain(AgentProductToolNames.GetQueryDiagnostics));
            Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Not.Contain(AgentProductToolNames.GetCollectionSchema),
                "A amostragem ao vivo permanece fechada até a UI obter consentimento local delimitado.");
        });

        vm.MongoDocuments = true;
        vm.ReadTools.Single(tool => tool.Name == AgentProductToolNames.GetQueryResults).IsEnabled = true;
        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(repository.Saved!.ProviderId, Is.EqualTo(AgentProviderIds.ClaudeCodeSubscription));
            Assert.That(repository.Saved.DataSending.MongoDocuments, Is.True);
            Assert.That(repository.Saved.EnabledReadTools, Does.Contain(AgentProductToolNames.GetQueryResults));
        });
    }

    [Test]
    public async Task LocalAgentGetsExistingProductToolPermissionsWithoutExternalDestinationConsent()
    {
        var repository = new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound),
        };
        var vm = new AgentPermissionsViewModel(repository, null, LocalAgentProvider.Id, "IA local", null, [],
            productToolsAvailable: true, clock: TimeProvider.System);

        await vm.LoadTask;

        Assert.Multiple(() =>
        {
            Assert.That(vm.ShowMongoDocumentConsent, Is.True);
            Assert.That(vm.ShowFileCreation, Is.True);
            Assert.That(vm.ShowNativeToolOptions, Is.False, "Local chat uses the product registry, never native tools.");
            Assert.That(vm.ShowExternalDestinationConsent, Is.False, "An in-process provider has no external destination to authorize.");
            Assert.That(vm.ShowToolCallLimit, Is.True);
            Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Contain(AgentProductToolNames.GetQueryResults));
            Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Contain(AgentProductToolNames.GetQueryDiagnostics));
            Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Not.Contain(AgentProductToolNames.GetCollectionSchema));
            Assert.That(vm.MongoDocuments, Is.False, "Document result transfer stays opt-in even for local inference.");
            Assert.That(vm.NativeFileWrite, Is.False, "File creation stays opt-in.");
        });

        vm.MongoDocuments = true;
        vm.ReadTools.Single(tool => tool.Name == AgentProductToolNames.GetQueryResults).IsEnabled = true;
        vm.NativeFileWrite = true;
        await vm.SaveCommand.ExecuteAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(repository.Saved!.ProviderId, Is.EqualTo(LocalAgentProvider.Id));
            Assert.That(repository.Saved.DataSending.MongoDocuments, Is.True);
            Assert.That(repository.Saved.EnabledReadTools, Does.Contain(AgentProductToolNames.GetQueryResults));
            Assert.That(repository.Saved.NativeFileWrite, Is.True);
        });
    }

    [Test]
    public async Task NoProviderSeesLiveSchemaSamplingWithoutItsDedicatedConsentFlow()
    {
        foreach (var provider in new[] { AgentProviderIds.GitHubCopilotSubscription, AgentProviderIds.ClaudeCodeSubscription, "other-provider" })
        {
            var repository = new PermissionsRepository
            {
                LoadResult = AgentPersistenceResult.Failure<AgentProviderPermissions>(AgentPersistenceStatus.NotFound),
            };
            var vm = new AgentPermissionsViewModel(repository, null, provider, provider, null, [],
                productToolsAvailable: true, clock: TimeProvider.System);
            await vm.LoadTask;
            Assert.That(vm.ReadTools.Select(tool => tool.Name), Does.Not.Contain(AgentProductToolNames.GetCollectionSchema), provider);
        }
    }

    [Test]
    public async Task ConnectionScopeAndReadToolSelectionsUpdatePersistedPermissionModel()
    {
        var connectionA = Guid.NewGuid();
        var connectionB = Guid.NewGuid();
        var repository = new PermissionsRepository
        {
            LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default("claude")),
        };
        var vm = new AgentPermissionsViewModel(repository, null, "claude", "Claude", null,
            [new(connectionA, "A"), new(connectionB, "B")], productToolsAvailable: true, clock: TimeProvider.System);

        await vm.LoadTask;
        vm.LimitConnections = true;
        vm.Connections.Single(item => item.Id == connectionB).IsSelected = false;
        var toolName = vm.ReadTools[0].Name;
        vm.ReadTools[0].IsEnabled = false;

        await vm.SaveCommand.ExecuteAsync(null);

        Assert.That(repository.Saved, Is.Not.Null);
        Assert.That(repository.Saved!.ConnectionScope, Is.EqualTo(AgentConnectionScope.Selected));
        Assert.That(repository.Saved.SelectedConnectionIds, Is.EquivalentTo(new[] { connectionA }));
        Assert.That(repository.Saved.EnabledReadTools, Does.Not.Contain(toolName));
    }

    [Test]
    public async Task LocalAgentAvailabilityExplainsEveryToolAndDoesNotClaimSendingIsBlocked()
    {
        var stored = AgentProviderPermissions.Default(LocalAgentProvider.Id) with
        {
            EditProposals = new AgentEditProposalPermissions { ActiveFile = true, OtherWorkspaceFiles = true },
            NativeFileWrite = true,
        };
        var vm = new AgentPermissionsViewModel(new PermissionsRepository { LoadResult = AgentPersistenceResult.Success(stored) },
            null, LocalAgentProvider.Id, "IA local", @"D:\removed", [], productToolsAvailable: true, clock: TimeProvider.System,
            hasWorkspaceFolder: false);
        await vm.LoadTask;
        var text = LocalizationViewModel.Current;
        AgentToolAvailabilityItem Tool(string name) => vm.ToolAvailability.Single(item => item.Name == name);

        Assert.Multiple(() =>
        {
            Assert.That(vm.Status, Is.EqualTo(text.Resolve("agentPermissionsLocalReady")));
            Assert.That(vm.Sections.Select(section => section.Key), Does.Not.Contain(AgentPermissionsViewModel.SectionAuthorization));
            Assert.That(vm.ShowAvailabilityConsentNotice, Is.False);
            Assert.That(vm.ToolAvailability.Select(item => item.Name), Is.EquivalentTo(vm.ReadTools.Select(tool => tool.Name)
                .Append(AgentProductToolNames.ProposeFileEdit).Append(AgentProductToolNames.CreateWorkspaceFile)),
                "Every tool the permissions can grant must be listed with its effective state.");
            Assert.That(Tool(AgentProductToolNames.ProposeFileEdit).IsAvailable, Is.True);
            Assert.That(Tool(AgentProductToolNames.ProposeFileEdit).Detail, Is.EqualTo(text.Resolve("agentToolProposeActiveNoFolder")));
            Assert.That(Tool(AgentProductToolNames.CreateWorkspaceFile).IsAvailable, Is.False);
            Assert.That(Tool(AgentProductToolNames.CreateWorkspaceFile).Detail, Is.EqualTo(text.Resolve("agentToolReasonNoFolder")));
            Assert.That(Tool(AgentProductToolNames.GetCachedSchema).Detail,
                Is.EqualTo(text.Format("agentToolReasonRequires", text.Resolve("agentPermissionsSendSchema"))));
            Assert.That(Tool(AgentProductToolNames.GetQueryResults).Detail, Is.EqualTo(text.Resolve("agentToolReasonNotSelected")));
            Assert.That(Tool(AgentProductToolNames.ListDatabases).IsAvailable, Is.True);
        });

        // The list follows unsaved edits, through the same policy as the next turn.
        vm.InferredSchema = true;
        vm.EditActiveFile = false;
        Assert.Multiple(() =>
        {
            Assert.That(Tool(AgentProductToolNames.GetCachedSchema).IsAvailable, Is.True);
            Assert.That(Tool(AgentProductToolNames.ProposeFileEdit).IsAvailable, Is.False,
                "Sem pasta, sobra apenas o destino por path, que responderia NoWorkspace.");
            Assert.That(Tool(AgentProductToolNames.ProposeFileEdit).Detail, Is.EqualTo(text.Resolve("agentToolReasonNoFolder")));
            Assert.That(vm.ToolAvailabilitySummary, Is.EqualTo(text.Format("agentToolsAvailabilitySummary",
                vm.ToolAvailability.Count(item => item.IsAvailable), vm.ToolAvailability.Count)));
        });
    }

    [Test]
    public async Task ExternalProviderAvailabilityListsNativeToolsAndTheMissingConsent()
    {
        var vm = new AgentPermissionsViewModel(new PermissionsRepository
            {
                LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default(AgentProviderIds.ClaudeCodeSubscription)),
            }, null, AgentProviderIds.ClaudeCodeSubscription, "Claude", @"D:\ws", [], productToolsAvailable: true,
            clock: TimeProvider.System, section: AgentPermissionsViewModel.SectionTools, hasWorkspaceFolder: true);
        await vm.LoadTask;
        Assert.Multiple(() =>
        {
            Assert.That(vm.SelectedSectionKey, Is.EqualTo(AgentPermissionsViewModel.SectionTools));
            Assert.That(vm.ShowAvailabilityConsentNotice, Is.True);
            Assert.That(vm.ToolAvailability.Select(item => item.Name), Is.SupersetOf(NativeToolNames));
            Assert.That(vm.ToolAvailability.Single(item => item.Name == "Read").IsAvailable, Is.True);
            Assert.That(vm.ToolAvailability.Single(item => item.Name == "Grep").Detail,
                Is.EqualTo(LocalizationViewModel.Current.Resolve("agentToolReasonGrepExclusions")));
            Assert.That(vm.ToolAvailability.Single(item => item.Name == "Bash").IsAvailable, Is.False);
            Assert.That(vm.Sections.Last().Key, Is.EqualTo(AgentPermissionsViewModel.SectionAuthorization));
        });
    }

    [Test, NonParallelizable]
    public async Task SectionedPermissionsWindowRendersEverySectionInBothThemes()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            var localization = LocalizationViewModel.Current;
            var previous = localization.Language;
            try
            {
                foreach (var (providerId, providerName, workspace) in new[]
                         {
                             (LocalAgentProvider.Id, "IA local", (string?)null),
                             (AgentProviderIds.ClaudeCodeSubscription, "Claude (assinatura)", @"D:\ws"),
                         })
                {
                    foreach (var language in SectionLanguages)
                    {
                        localization.Language = language;
                        var vm = new AgentPermissionsViewModel(new PermissionsRepository
                            {
                                LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default(providerId)),
                            }, null, providerId, providerName, workspace, [new(Guid.NewGuid(), "Produção")],
                            productToolsAvailable: true, clock: TimeProvider.System, hasWorkspaceFolder: workspace is not null);
                        var window = new AgentPermissionsWindow { DataContext = vm };
                        window.Show();
                        try
                        {
                            await vm.LoadTask;
                            var directory = UiEvidenceDirectory.Current();
                            Directory.CreateDirectory(directory);
                            foreach (var section in vm.Sections.Select(item => item.Key).ToArray())
                            foreach (var (theme, themeName) in new[] { (ThemeVariant.Light, "Light"), (ThemeVariant.Dark, "Dark") })
                            foreach (var size in new[] { new Size(960, 720), new Size(520, 500) })
                            {
                                Avalonia.Application.Current!.RequestedThemeVariant = theme;
                                window.Width = size.Width;
                                window.Height = size.Height;
                                window.Navigate(section);
                                window.UpdateLayout();
                                Dispatcher.UIThread.RunJobs();
                                window.UpdateLayout();
                                Assert.That(window.FindControl<TextBlock>("SectionTitle")!.Text,
                                    Is.EqualTo(vm.Sections.Single(item => item.Key == section).Label));
                                Assert.That(window.FindControl<Button>("SavePermissionsButton")!.IsEffectivelyVisible, Is.True);
                                foreach (var block in window.GetVisualDescendants().OfType<TextBlock>()
                                             .Where(block => block.IsEffectivelyVisible && block.TextWrapping == Avalonia.Media.TextWrapping.Wrap))
                                    Assert.That(block.TextLayout.Width, Is.LessThanOrEqualTo(block.Bounds.Width + 1),
                                        $"{providerId}/{language}/{section}/{size}: {block.Text}");
                                using var frame = window.CaptureRenderedFrame();
                                frame!.Save(Path.Combine(directory,
                                    $"agent-permissions-sections-{providerId}-{language}-{section}-{themeName}-{size.Width}x{size.Height}.png"),
                                    new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                            }
                        }
                        finally { window.Close(); }
                    }
                }
            }
            finally
            {
                localization.Language = previous;
                Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
            return true;
        }, CancellationToken.None);
    }

    private static AgentPermissionsViewModel Create(PermissionsRepository repository) =>
        new(repository, null, "claude", "Claude", null, [], productToolsAvailable: false, clock: TimeProvider.System);

    [Test]
    [NonParallelizable]
    public async Task OpenPermissionsWindowRelocalizesToolAndConsentTextWithoutChangingPermissions()
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly);
        await session.Dispatch(async () =>
        {
            var localization = LocalizationViewModel.Current;
            var previous = localization.Language;
            localization.Language = "pt-BR";
            var providerId = AgentProviderIds.GitHubCopilotSubscription;
            var repository = new PermissionsRepository
            {
                LoadResult = AgentPersistenceResult.Success(AgentProviderPermissions.Default(providerId))
            };
            var vm = new AgentPermissionsViewModel(repository, null, providerId, "Synthetic", null,
                [], productToolsAvailable: true, clock: TimeProvider.System);
            var window = new AgentPermissionsWindow { DataContext = vm, Width = 960, Height = 760 };
            window.Show();
            try
            {
                await vm.LoadTask.WaitAsync(TimeSpan.FromSeconds(5));
                window.Navigate(AgentPermissionsViewModel.SectionTools);
                window.UpdateLayout();
                var tool = vm.ReadTools[0];
                var toolName = tool.Name;
                var enabled = tool.IsEnabled;
                var technicalList = string.Join(", ", vm.ReadTools.Select(item => item.Name));
                var directory = UiEvidenceDirectory.Current();
                Directory.CreateDirectory(directory);
                foreach (var (culture, available, label, consent, noWorkspace) in new[]
                {
                    ("pt-BR", "Tools do produto somente leitura disponíveis: ", "Permitir a ferramenta somente leitura ",
                        "Sem consentimento salvo. O envio continua bloqueado.", "Nenhuma pasta de workspace está aberta."),
                    ("en", "Read-only product tools available: ", "Allow the ",
                        "No saved consent. Sending remains blocked.", "No workspace folder is open."),
                    ("es", "Herramientas del producto de solo lectura disponibles: ", "Permitir la herramienta de solo lectura ",
                        "No hay consentimiento guardado. El envío sigue bloqueado.", "No hay una carpeta de workspace abierta."),
                    ("zh-CN", "可用的只读产品工具：", "允许 ", "尚未保存同意，发送仍被阻止。", "未打开工作区文件夹。")
                })
                {
                    localization.Language = culture;
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    var toolLabel = label + toolName + (culture == "en" ? " read-only tool" : culture == "zh-CN" ? " 只读工具" : "");
                    Assert.Multiple(() =>
                    {
                        Assert.That(vm.ProductToolsStatus, Is.EqualTo(available + technicalList));
                        Assert.That(tool.DisplayName, Is.EqualTo(toolLabel));
                        Assert.That(vm.ConsentStatusText, Is.EqualTo(consent));
                        Assert.That(vm.WorkspacePath, Is.EqualTo(noWorkspace), culture);
                        Assert.That(window.FindControl<TextBlock>("PermissionsStatus")!.Text, Is.EqualTo(consent));
                        Assert.That(window.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == available + technicalList), Is.True);
                        Assert.That(window.GetVisualDescendants().OfType<TextBlock>()
                            .Any(text => text.IsEffectivelyVisible && text.Text == noWorkspace), Is.True, culture);
                        Assert.That(window.GetVisualDescendants().OfType<ToggleSwitch>()
                            .Any(toggle => Avalonia.Automation.AutomationProperties.GetName(toggle) == toolLabel), Is.True);
                        Assert.That(vm.ReadTools[0], Is.SameAs(tool));
                        Assert.That((tool.Name, tool.IsEnabled, vm.HasConsent), Is.EqualTo((toolName, enabled, false)));
                        Assert.That(repository.LoadCalls, Is.EqualTo(1));
                        Assert.That(repository.Saved, Is.Null);
                    });
                    using var image = window.CaptureRenderedFrame();
                    Assert.That(image, Is.Not.Null);
                    image!.Save(Path.Combine(directory, $"oc-09-005-permissions-{culture}.png"),
                        new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                }
            }
            finally
            {
                window.Close();
                localization.Language = previous;
            }
        }, CancellationToken.None);
    }
}
