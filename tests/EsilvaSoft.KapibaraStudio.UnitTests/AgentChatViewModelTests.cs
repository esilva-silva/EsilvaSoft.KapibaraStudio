using System.Runtime.CompilerServices;
using Avalonia.Headless;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Chat view models over the real <see cref="AgentRuntime"/> with credential-free test providers. Runs on the
/// Avalonia dispatcher so event handling is serialized exactly as in the application.
/// </summary>
[TestFixture, NonParallelizable]
public sealed class AgentChatViewModelTests
{
    private static readonly string[] OnlyUserMessage = ["oi"];
    // OfficialCliDelegated: login delegado ao binário oficial do Claude Code (ADR-053); nenhum OAuth próprio do app.
    private static readonly string[] OfficialMethods = ["None", "ApiKey", "OfficialCliDelegated", "OfficialAppServerDelegated"];

    private static Task<bool> RunOnUiAsync(Func<Task> body)
    {
        var session = HeadlessUnitTestSession.GetOrStartForAssembly(typeof(UiTestApp).Assembly);
        return session.Dispatch(async () =>
        {
            LocalizationViewModel.Current.Language = "pt-BR";
            await body();
            return true;
        }, CancellationToken.None);
    }

    private static AgentChatServices Services(IAgentRuntime runtime, IAgentProviderCatalog catalog,
        FakeAgentContextProvider? context = null, IAgentApprovalDetailsSource? details = null, TimeProvider? clock = null,
        params AgentProviderPermissions[] permissions) =>
        new(runtime, catalog, context ?? new FakeAgentContextProvider(), details, null, clock)
        {
            Permissions = new FakeAgentPermissionsRepository(permissions),
        };

    [Test]
    public async Task WithoutRuntimeTheFeatureIsUnavailableAndNothingCanBeSent()
    {
        await RunOnUiAsync(async () =>
        {
            var tab = new AgentChatTabFixture();
            await using var chat = new AgentChatViewModel(AgentChatServices.Unavailable, tab.Capture);
            chat.ComposerText = "listar coleções";

            Assert.That(chat.State, Is.EqualTo(AgentChatState.Unavailable));
            Assert.That(chat.StatusText, Does.Contain("indisponível").And.Contain("continuam funcionando"));
            Assert.That(chat.Providers, Is.Empty);
            Assert.That(chat.SendCommand.CanExecute(null), Is.False);
            Assert.That(chat.ConfigureCommand.CanExecute(null), Is.False);
            Assert.That(chat.CanChangeProvider, Is.False);
        });
    }

    [Test]
    public async Task EmptyCatalogAndMissingKeyAreExplicitStatesAndConnectingDoesNotConsent()
    {
        await RunOnUiAsync(async () =>
        {
            await using var runtime = new AgentRuntime([new ScriptedAgentProvider("ext")], new AllowingInteractionAuthority());
            var tab = new AgentChatTabFixture();
            await using (var empty = new AgentChatViewModel(Services(runtime, new FakeAgentCatalog()), tab.Capture))
            {
                Assert.That(empty.State, Is.EqualTo(AgentChatState.NoProvider));
                Assert.That(empty.StatusText, Does.Contain("Nenhum provider"));
            }

            var catalog = new FakeAgentCatalog(FakeAgentCatalog.External("ext", "Externo A", AgentProviderAuthState.NotConfigured));
            await using var chat = new AgentChatViewModel(Services(runtime, catalog), tab.Capture);
            chat.ComposerText = "oi";
            Assert.That(chat.State, Is.EqualTo(AgentChatState.NotAuthenticated));
            Assert.That(chat.SendCommand.CanExecute(null), Is.False);

            // The account becomes configured: the destination is shown but consent is still off and required to send.
            catalog.Providers[0] = FakeAgentCatalog.External("ext", "Externo A");
            chat.ReloadProviders();
            Assert.That(chat.State, Is.EqualTo(AgentChatState.Ready));
            await chat.Initialization;
            Assert.That(chat.CurrentPermissions?.HasExternalDestinationConsent, Is.False,
                "Configuring the account must not consent to sending data.");
            Assert.That(chat.SendBlock, Is.EqualTo(AgentSendBlock.ConsentMissing));
            Assert.That(chat.DestinationText, Is.EqualTo("Externo"));
            Assert.That(chat.SendCommand.CanExecute(null), Is.False, "External send requires explicit consent.");
            chat.OnPermissionsSaved(AgentProviderPermissions.Default("ext") with
            {
                ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            });
            Assert.That(chat.SendCommand.CanExecute(null), Is.True);
        });
    }

    [Test]
    public async Task RestoredConversationKeepsSavedModelUntilAutomaticAccountCatalogFinishes()
    {
        await RunOnUiAsync(async () =>
        {
            var providerId = "restored-cli";
            var conversationId = Guid.NewGuid();
            const string savedModel = "model-from-session";
            var accountGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var accounts = new StartupAccountManager(providerId, accountGate.Task);
            var initial = new AgentProviderPresentation(providerId, "CLI de teste", AgentDataDestinationKind.External,
                false, [], [AgentAuthenticationMethod.OfficialCliDelegated], AgentProviderAuthState.Unknown,
                UnavailableReason: "StatusNotReported");
            var catalog = new MutableAgentCatalog(initial)
            {
                OnRefresh = _ => initial with
                {
                    IsAvailable = true,
                    Models = [savedModel, "model-current"],
                    AuthState = AgentProviderAuthState.Configured,
                    UnavailableReason = null,
                },
            };
            var availability = new AgentProviderAvailabilityService(catalog, accounts: accounts);
            var conversation = new AgentConversation(conversationId, providerId, "Conversa salva", savedModel,
                AgentOperationMode.Agent, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1, []);
            var repo = new RestoredConversationRepository(conversation);
            await using var runtime = new AgentRuntime([new ScriptedAgentProvider(providerId)], new AllowingInteractionAuthority());
            var services = new AgentChatServices(runtime, catalog, new FakeAgentContextProvider(), AccountManager: accounts)
            {
                Availability = availability,
                Conversations = repo,
                Permissions = new FakeAgentPermissionsRepository([AgentProviderPermissions.Default(providerId)]),
            };
            await using var chat = new AgentChatViewModel(services, new AgentChatTabFixture().Capture,
                new AgentPanelPreferences { SelectedProviderId = providerId, SelectedModelId = savedModel, ActiveConversationId = conversationId });

            await accounts.CheckEntered.Task;
            Assert.Multiple(() =>
            {
                Assert.That(chat.SelectedModel, Is.EqualTo(savedModel));
                Assert.That(chat.ActiveConversation.ModelId, Is.EqualTo(savedModel));
                Assert.That(chat.Models, Does.Contain(savedModel), "A pending restored selection remains represented during discovery.");
            });

            accountGate.SetResult();
            await chat.Initialization;

            Assert.Multiple(() =>
            {
                Assert.That(chat.SelectedModel, Is.EqualTo(savedModel));
                Assert.That(chat.ActiveConversation.ModelId, Is.EqualTo(savedModel));
                Assert.That(chat.Models, Does.Contain(savedModel));
            });
        });
    }

    [Test]
    public async Task DirectSendCapturesTheActiveTabBeforeTheFirstAwait()
    {
        await RunOnUiAsync(async () =>
        {
            var provider = new ScriptedAgentProvider("local");
            await using var runtime = new AgentRuntime([provider], new AllowingInteractionAuthority());
            var tab = new AgentChatTabFixture();
            await using var chat = new AgentChatViewModel(
                Services(runtime, new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local de teste"))), tab.Capture);
            await chat.Initialization;
            chat.ComposerText = "explique os índices";
            var send = chat.SendCommand.ExecuteAsync(null);
            tab.Collection = "invoices";
            tab.Version = 2;
            await send;
            var request = provider.Sessions.Single().Requests.Single();
            Assert.That(request.DocumentVersion, Is.EqualTo(1));
            Assert.That(request.TabId, Is.EqualTo("tab-a"));
        });
    }

    [Test]
    public async Task HistoryOptOutIsCapturedForProviderOwnedSessionRetention()
    {
        await RunOnUiAsync(async () =>
        {
            var provider = new ScriptedAgentProvider("ext");
            await using var runtime = new AgentRuntime([provider], new AllowingInteractionAuthority());
            var permissions = AgentProviderPermissions.Default("ext") with
            {
                KeepHistory = false,
                ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            };
            var catalog = new FakeAgentCatalog(FakeAgentCatalog.External("ext", "Externo"));
            await using var chat = new AgentChatViewModel(
                Services(runtime, catalog, permissions: [permissions]), new AgentChatTabFixture().Capture);
            await chat.Initialization;
            chat.ComposerText = "mensagem sintética";

            await chat.SendCommand.ExecuteAsync(null);

            Assert.That(provider.Options.Single().PersistProviderSession, Is.False,
                "The opt-out must reach providers that support volatile session storage.");
        });
    }

    [Test]
    public async Task CustomToolCapabilityDoesNotDependOnMcpChannelAvailability()
    {
        await RunOnUiAsync(async () =>
        {
            var provider = new ScriptedAgentProvider("custom-tools");
            await using var runtime = new AgentRuntime([provider], new AllowingInteractionAuthority());
            var permissions = AgentProviderPermissions.Default("custom-tools") with
            {
                ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            };
            // The catalog reports a provider-owned custom-tool channel. AgentChatServices intentionally has no MCP port.
            var catalog = new FakeAgentCatalog(FakeAgentCatalog.External("custom-tools", "Custom tools"));
            await using var chat = new AgentChatViewModel(
                Services(runtime, catalog, permissions: [permissions]), new AgentChatTabFixture().Capture);
            await chat.Initialization;
            chat.ComposerText = "usar ferramenta autorizada";

            await chat.SendCommand.ExecuteAsync(null);

            Assert.That(provider.Sessions.Single().Requests.Single().Plan?.ProductTools, Is.Not.Empty,
                "Provider custom tools must be represented by the plan without requiring an MCP service.");
        });
    }

    [Test]
    public async Task DirectSendStreamsTheAnswerAndKeepsTheCapturedTabIdentity()
    {
        await RunOnUiAsync(async () =>
        {
            var provider = new ScriptedAgentProvider("local");
            await using var runtime = new AgentRuntime([provider], new AllowingInteractionAuthority());
            var tab = new AgentChatTabFixture { Selection = "db.orders.find({})" };
            await using var chat = new AgentChatViewModel(
                Services(runtime, new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local de teste"))), tab.Capture);
            await chat.Initialization;
            chat.ComposerText = "revise a seleção";
            Assert.That(chat.SendCommand.CanExecute(null), Is.True,
                $"Send blocked: {chat.SendBlock}; permissions={chat.CurrentPermissions is not null}; status={chat.StatusText}");
            await chat.SendCommand.ExecuteAsync(null);

            Assert.That(provider.Sessions, Has.Count.EqualTo(1),
                $"state={chat.State}; block={chat.SendBlock}; status={chat.StatusText}; items={chat.Items.Count}");
            Assert.That(chat.State, Is.EqualTo(AgentChatState.Completed));
            var request = provider.Sessions.Single().Requests.Single();
            Assert.That(request.UserMessage, Is.EqualTo("revise a seleção"));
            Assert.That(request.TabId, Is.EqualTo("tab-a"));
            Assert.That(request.DocumentVersion, Is.EqualTo(tab.Version));
            var messages = chat.Items.OfType<AgentChatMessageItem>().ToArray();
            Assert.That(messages.Select(item => item.Role), Is.EqualTo(new[] { AgentChatRole.User, AgentChatRole.Agent }));
            Assert.That(messages[1].Content, Is.EqualTo("ok"));
            Assert.That(messages[1].IsStreaming, Is.False);
            Assert.That(chat.ComposerText, Is.Empty);
        });
    }

    [Test]
    public async Task SwitchingProviderStartsANewConversationAndRequiresItsOwnConsent()
    {
        await RunOnUiAsync(async () =>
        {
            var first = new ScriptedAgentProvider("ext-a") { Script = (_, request, _) => ScriptedAgentProvider.Reply(request, "segredo-da-conversa-A") };
            var second = new ScriptedAgentProvider("ext-b");
            await using var runtime = new AgentRuntime([first, second], new AllowingInteractionAuthority());
            var tab = new AgentChatTabFixture();
            var catalog = new FakeAgentCatalog(FakeAgentCatalog.External("ext-a", "Externo A"), FakeAgentCatalog.External("ext-b", "Externo B"));
            await using var chat = new AgentChatViewModel(Services(runtime, catalog, permissions:
                [AgentProviderPermissions.Default("ext-a") with { ExternalDestinationConsentAt = DateTimeOffset.UtcNow }]), tab.Capture);
            await chat.Initialization;
            chat.ComposerText = "mensagem A";
            await chat.SendCommand.ExecuteAsync(null);
            Assert.That(chat.Items, Has.Count.EqualTo(2));

            chat.SelectedProvider = chat.Providers.Single(option => option.ProviderId == "ext-b");
            await AgentChatWait.UntilAsync(() => chat.SendBlock == AgentSendBlock.ConsentMissing);
            Assert.That(chat.CurrentPermissions?.HasExternalDestinationConsent, Is.False);
            Assert.That(chat.Items, Is.Empty);

            chat.OnPermissionsSaved(AgentProviderPermissions.Default("ext-b") with
            {
                ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            });
            chat.ComposerText = "mensagem B";
            await chat.SendCommand.ExecuteAsync(null);
            var sent = second.Sessions.Single().Requests.Single();
            Assert.That(sent.UserMessage, Is.EqualTo("mensagem B"));
            Assert.That(second.Sessions.Single().Requests, Has.Count.EqualTo(1));
            Assert.That(second.Options.Single().ProviderId, Is.EqualTo("ext-b"));
        });
    }

    [Test]
    public async Task CancellingOneConversationDoesNotCancelAnotherInTheGlobalChat()
    {
        await RunOnUiAsync(async () =>
        {
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var provider = new ScriptedAgentProvider("local") { Script = (_, request, token) => Slow(request, release.Task, token) };
            await using var runtime = new AgentRuntime([provider], new AllowingInteractionAuthority());
            var catalog = new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local de teste"));
            await using var chat = new AgentChatViewModel(Services(runtime, catalog), new AgentChatTabFixture().Capture);
            await chat.Initialization;
            chat.ComposerText = "trabalho longo A";
            var turnA = chat.SendCommand.ExecuteAsync(null);
            await AgentChatWait.UntilAsync(() => chat.ActiveConversation.IsBusy);
            var conversationA = chat.ActiveConversation;

            chat.NewConversationCommand.Execute(null);
            var conversationB = chat.ActiveConversation;
            Assert.That(conversationB, Is.Not.SameAs(conversationA));
            chat.ComposerText = "trabalho longo B";
            var turnB = chat.SendCommand.ExecuteAsync(null);
            await AgentChatWait.UntilAsync(() => provider.Sessions.Count == 2 && conversationB.IsBusy);

            await chat.CancelTurnCommand.ExecuteAsync(null);
            await turnB;
            Assert.That(conversationB.IsBusy, Is.False);
            Assert.That(conversationA.IsBusy, Is.True, "The older conversation continues running.");

            release.SetResult();
            await turnA;
            Assert.That(conversationA.Items.OfType<AgentChatMessageItem>().Last().Content, Does.EndWith("fim"));
            Assert.That(conversationB.Items.OfType<AgentChatMessageItem>().Last().Content, Does.Not.Contain("fim"));
        });
    }

    [Test]
    public async Task EventsOfAnotherTurnOrSessionAreDiscarded()
    {
        await RunOnUiAsync(async () =>
        {
            var runtime = new ChannelAgentRuntime();
            var tab = new AgentChatTabFixture();
            await using var chat = new AgentChatViewModel(
                Services(runtime, new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local de teste"))), tab.Capture);
            await chat.Initialization;
            chat.ComposerText = "oi";
            var send = chat.SendCommand.ExecuteAsync(null);
            await AgentChatWait.UntilAsync(() => runtime.LastRequest is not null);
            var turn = runtime.LastRequest!.TurnId;
            var foreign = AgentMessageId.New();
            runtime.Push(AgentTurnId.New(), AgentEventKind.MessageDelta, "de outra aba", message: foreign);
            runtime.Push(turn, AgentEventKind.MessageDelta, "de outra sessão", message: foreign, session: AgentSessionId.New());
            runtime.Push(turn, AgentEventKind.TaskCompleted, outcome: AgentTurnOutcome.Completed);
            await send;

            Assert.That(chat.Items.OfType<AgentChatMessageItem>().Select(item => item.Content), Is.EqualTo(OnlyUserMessage));
            Assert.That(chat.State, Is.EqualTo(AgentChatState.Completed));
        });
    }

    [Test]
    public async Task LateEventsFromACancelledTurnDoNotChangeTheNewTurnInTheSameConversation()
    {
        await RunOnUiAsync(async () =>
        {
            var deadline = TimeSpan.FromSeconds(5);
            var runtime = new ChannelAgentRuntime();
            await using var chat = new AgentChatViewModel(
                Services(runtime, new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local de teste"))),
                new AgentChatTabFixture().Capture);
            await chat.Initialization.WaitAsync(deadline);
            var conversation = chat.ActiveConversation;
            chat.ComposerText = "pedido A";
            var first = chat.SendCommand.ExecuteAsync(null);
            await AgentChatWait.UntilAsync(() => runtime.LastRequest is not null);
            var turnA = runtime.LastRequest!.TurnId;
            await chat.CancelTurnCommand.ExecuteAsync(null).WaitAsync(deadline);
            Assert.That(runtime.CancelCalls, Is.EqualTo(1));
            runtime.Push(turnA, AgentEventKind.TaskCompleted, outcome: AgentTurnOutcome.Cancelled);
            await first.WaitAsync(deadline);
            Assert.That(conversation.IsBusy, Is.False);

            chat.ComposerText = "pedido B";
            var second = chat.SendCommand.ExecuteAsync(null);
            await AgentChatWait.UntilAsync(() => runtime.LastRequest is { } request && request.TurnId != turnA);
            var turnB = runtime.LastRequest!.TurnId;
            Assert.That(chat.ActiveConversation, Is.SameAs(conversation));
            var expectedBeforeReply = chat.Items.OfType<AgentChatMessageItem>().Select(item => item.Content).ToArray();
            const string stale = "delta antigo que chegou ao consumidor";
            const string reply = "resposta exclusiva do turno B";
            runtime.Push(turnA, AgentEventKind.MessageDelta, stale, message: AgentMessageId.New());
            runtime.Push(turnA, AgentEventKind.TaskCompleted, outcome: AgentTurnOutcome.Cancelled);
            runtime.Push(turnB, AgentEventKind.MessageDelta, reply, message: AgentMessageId.New());
            await AgentChatWait.UntilAsync(() => chat.Items.OfType<AgentChatMessageItem>().Any(item => item.Content == reply));
            Assert.Multiple(() =>
            {
                Assert.That(runtime.YieldedEvents.Any(item => item.TurnId == turnA && item.Kind == AgentEventKind.MessageDelta), Is.True);
                Assert.That(runtime.YieldedEvents.Count(item => item.TurnId == turnA && item.Kind == AgentEventKind.TaskCompleted), Is.EqualTo(2));
                Assert.That(conversation.IsBusy, Is.True);
                Assert.That(chat.Items.OfType<AgentChatMessageItem>().Select(item => item.Content),
                    Is.EqualTo(expectedBeforeReply.Append(reply)));
            });

            runtime.Push(turnB, AgentEventKind.TaskCompleted, outcome: AgentTurnOutcome.Completed);
            await second.WaitAsync(deadline);
            Assert.That(conversation.IsBusy, Is.False);
            Assert.That(chat.State, Is.EqualTo(AgentChatState.Completed));
        });
    }

    [Test]
    public async Task HistoryFilteringKeepsThePublishedCollectionRowsDatesAndActiveConversation()
    {
        await RunOnUiAsync(async () =>
        {
            var clock = new ManualTimeProvider();
            var now = clock.GetLocalNow();
            const string providerId = "local";
            const string providerName = "Local de teste";
            var active = new AgentConversation(Guid.NewGuid(), providerId, "Alpha", null,
                AgentOperationMode.Agent, null, now, now, 1, []);
            var second = Guid.NewGuid();
            var third = Guid.NewGuid();
            var repository = new RestoredConversationRepository(active)
            {
                Summaries =
                [
                    new(active.Id, providerId, active.Title, now, active.Revision),
                    new(second, "unregistered", "Beta", now, 1),
                    new(third, null, "Alpha yesterday", now.AddDays(-1), 1)
                ]
            };
            var services = Services(new ChannelAgentRuntime(), new FakeAgentCatalog(FakeAgentCatalog.Local(providerId, providerName)),
                clock: clock) with { Conversations = repository };
            await using var chat = new AgentChatViewModel(services, new AgentChatTabFixture().Capture,
                new AgentPanelPreferences { SelectedProviderId = providerId, ActiveConversationId = active.Id });
            await chat.Initialization.WaitAsync(TimeSpan.FromSeconds(5));
            await chat.LoadHistoryCommand.ExecuteAsync(null).WaitAsync(TimeSpan.FromSeconds(5));
            var published = chat.HistoryItems;
            var rows = published.ToArray();
            Assert.Multiple(() =>
            {
                Assert.That(rows.Select(row => row.Id), Is.EqualTo(new[] { active.Id, second, third }));
                Assert.That(rows[0].ProviderName, Is.EqualTo(providerName));
                Assert.That(rows[1].ProviderName, Is.EqualTo("unregistered"));
                Assert.That(rows[2].ProviderName, Is.Null);
                Assert.That(rows[0].DateGroup, Is.EqualTo(LocalizationViewModel.Current.Resolve("agentHistoryToday")));
                Assert.That(rows[1].DateGroup, Is.EqualTo(rows[0].DateGroup));
                Assert.That(rows[1].ShowsDateGroup, Is.False);
                Assert.That(rows[2].DateGroup, Is.EqualTo(LocalizationViewModel.Current.Resolve("agentHistoryYesterday")));
                Assert.That(rows[2].ShowsDateGroup, Is.True);
                Assert.That(rows.Single(row => row.IsActive).Id, Is.EqualTo(active.Id));
            });

            chat.HistorySearch = "  bEtA  ";
            Assert.That(chat.HistoryItems, Is.SameAs(published));
            Assert.That(published.Single(), Is.SameAs(rows[1]));
            Assert.That(published.Single().ShowsDateGroup, Is.True);
            Assert.That(published.Single().IsActive, Is.False);
            chat.HistorySearch = "";
            Assert.That(published[0], Is.SameAs(rows[0]));
            Assert.That(published[0].IsActive, Is.True);
        });
    }

    [Test]
    public async Task ApprovalExpiredByTheRuntimeClosesTheCardAndNothingIsGranted()
    {
        await RunOnUiAsync(async () =>
        {
            var approvalId = AgentApprovalId.New();
            var provider = new ScriptedAgentProvider("local") { Script = (session, _, token) => AskApproval(session, approvalId, "APROVADO: aprovar uma vez", token) };
            await using var runtime = new AgentRuntime([provider], new AllowingInteractionAuthority(),
                new AgentRuntimeOptions { ApprovalTimeout = TimeSpan.FromMilliseconds(300) });
            var tab = new AgentChatTabFixture();
            var details = new FakeApprovalDetailsSource(Details(DateTimeOffset.UtcNow.AddMinutes(2), AgentToolRisk.Write));
            await using var chat = new AgentChatViewModel(Services(runtime,
                new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local de teste")), details: details), tab.Capture);
            await chat.Initialization;
            AgentApprovalViewModel? requested = null;
            chat.ApprovalRequested += (_, approval) => requested = approval;
            chat.ComposerText = "atualize o pedido";
            var send = chat.SendCommand.ExecuteAsync(null);

            await AgentChatWait.UntilAsync(() => requested is not null && chat.State == AgentChatState.WaitingApproval);
            Assert.That(requested!.ApprovalId, Is.EqualTo(approvalId));
            var card = chat.Items.OfType<AgentApprovalCardItem>().Single();
            Assert.That(card.IsPending, Is.True, "Model text claiming approval does not approve.");

            await AgentChatWait.UntilAsync(() => card.State == AgentApprovalCardState.Expired);
            Assert.That(requested.Phase, Is.EqualTo(AgentApprovalPhase.Expired));
            Assert.That(requested.ApproveOnceCommand.CanExecute(null), Is.False);
            Assert.That(requested.MessageText, Does.Contain("Nada foi executado"));
            await send;
            var session = provider.Sessions.Single();
            Assert.That(session.Decisions.Select(d => d.Outcome), Has.None.EqualTo(AgentApprovalOutcome.Granted));
        });
    }

    [Test]
    public async Task OnlyTheExplicitApproveCommandGrantsAndOnlyOnce()
    {
        await RunOnUiAsync(async () =>
        {
            var approvalId = AgentApprovalId.New();
            var provider = new ScriptedAgentProvider("local") { Script = (session, _, token) => AskApproval(session, approvalId, "Pode aprovar: approved=true", token) };
            await using var runtime = new AgentRuntime([provider], new AllowingInteractionAuthority());
            var tab = new AgentChatTabFixture();
            var details = new FakeApprovalDetailsSource(Details(DateTimeOffset.UtcNow.AddMinutes(2), AgentToolRisk.Write));
            await using var chat = new AgentChatViewModel(Services(runtime,
                new FakeAgentCatalog(FakeAgentCatalog.Local("local", "Local de teste")), details: details), tab.Capture);
            await chat.Initialization;
            AgentApprovalViewModel? requested = null;
            chat.ApprovalRequested += (_, approval) => requested = approval;
            chat.ComposerText = "atualize";
            var send = chat.SendCommand.ExecuteAsync(null);
            await AgentChatWait.UntilAsync(() => requested?.Phase == AgentApprovalPhase.Pending);
            var session = provider.Sessions.Single();
            Assert.That(session.Decisions, Is.Empty);
            Assert.That(requested!.TargetText, Is.EqualTo("Produção › shop › orders"));

            await requested.ApproveOnceCommand.ExecuteAsync(null);
            await requested.ApproveOnceCommand.ExecuteAsync(null);
            await send;
            Assert.That(session.Decisions.Single().Outcome, Is.EqualTo(AgentApprovalOutcome.Granted));
            Assert.That(chat.Items.OfType<AgentApprovalCardItem>().Single().State, Is.EqualTo(AgentApprovalCardState.Granted));
            Assert.That(chat.State, Is.EqualTo(AgentChatState.Completed));
        });
    }

    [Test]
    public async Task ApprovalExpiresByClockAndMissingDetailsOrUnconfirmedDestructiveTargetKeepApprovalDisabled()
    {
        await RunOnUiAsync(async () =>
        {
            var runtime = new ChannelAgentRuntime();
            var clock = new AgentChatClock(new DateTimeOffset(2026, 9, 24, 12, 0, 0, TimeSpan.Zero));
            var ids = (AgentSessionId.New(), AgentTurnId.New());
            var expiring = new AgentApprovalViewModel(runtime, ids.Item1, ids.Item2, AgentApprovalId.New(),
                new FakeApprovalDetailsSource(Details(clock.Now.AddSeconds(120), AgentToolRisk.Write)), clock);
            await expiring.LoadAsync(CancellationToken.None);
            Assert.That(expiring.RemainingText, Is.EqualTo("Expira em 2:00"));
            Assert.That(expiring.ApproveOnceCommand.CanExecute(null), Is.True);
            clock.Now = clock.Now.AddSeconds(121);
            await expiring.ApproveOnceCommand.ExecuteAsync(null);
            Assert.That(expiring.Phase, Is.EqualTo(AgentApprovalPhase.Expired));
            Assert.That(expiring.ApproveOnceCommand.CanExecute(null), Is.False);
            Assert.That(runtime.Decisions, Is.Empty, "An expired approval never reaches the runtime.");

            var missing = new AgentApprovalViewModel(runtime, ids.Item1, ids.Item2, AgentApprovalId.New(), null, clock);
            await missing.LoadAsync(CancellationToken.None);
            Assert.That(missing.Phase, Is.EqualTo(AgentApprovalPhase.DetailsMissing));
            Assert.That(missing.ChangeText, Is.EqualTo("—"), "Unverified details never claim a read-only change.");
            Assert.That(missing.ApproveOnceCommand.CanExecute(null), Is.False);
            await missing.RejectCommand.ExecuteAsync(null);
            Assert.That(runtime.Decisions.Single().Outcome, Is.EqualTo(AgentApprovalOutcome.Denied));

            var destructive = new AgentApprovalViewModel(runtime, ids.Item1, ids.Item2, AgentApprovalId.New(),
                new FakeApprovalDetailsSource(Details(clock.Now.AddSeconds(120), AgentToolRisk.Destructive)), clock);
            await destructive.LoadAsync(CancellationToken.None);
            Assert.That(destructive.ApproveOnceCommand.CanExecute(null), Is.False);
            destructive.DestructiveConfirmation = "Orders";
            Assert.That(destructive.ApproveOnceCommand.CanExecute(null), Is.False, "Identification is exact.");
            destructive.DestructiveConfirmation = "orders";
            Assert.That(destructive.ApproveOnceCommand.CanExecute(null), Is.True);
        });
    }

    [Test]
    public async Task SettingsListOnlyOfficialMethodsNeverAuthenticateOnOpenAndNeverEchoTheKey()
    {
        await RunOnUiAsync(async () =>
        {
            Assert.That(Enum.GetNames<AgentAuthenticationMethod>(), Is.EquivalentTo(OfficialMethods));
            var credentials = new RecordingCredentialSetup();
            var catalog = new FakeAgentCatalog(FakeAgentCatalog.External("ext", "Externo A", AgentProviderAuthState.NotConfigured),
                FakeAgentCatalog.Local("local", "Local de teste"));
            var settings = new AgentSettingsViewModel(catalog, credentials, "ext");
            Assert.That(credentials.Calls, Is.Zero, "Opening settings must not start authentication.");
            Assert.That(settings.SelectedProvider!.AuthMethodsText, Is.EqualTo("Chave de API"));
            Assert.That(settings.RequiresApiKey, Is.True);

            const string key = "sk-test-CANARY-0123456789";
            settings.ApiKey = key;
            await settings.SaveApiKeyCommand.ExecuteAsync(null);
            Assert.That(credentials.LastKeySeen, Is.EqualTo(key));
            Assert.That(credentials.LastBuffer!.All(ch => ch == '\0'), Is.True, "The key buffer is cleared after the call.");
            Assert.That(settings.ApiKey, Is.Empty);
            Assert.That(settings.StatusText, Is.EqualTo("Chave salva no cofre do sistema."));

            credentials.Failure = new InvalidOperationException("vault said " + key);
            settings.ApiKey = key;
            await settings.SaveApiKeyCommand.ExecuteAsync(null);
            Assert.That(settings.StatusText, Does.Not.Contain("CANARY"));
            Assert.That(settings.IsStatusError, Is.True);

            settings.SelectedProvider = settings.Providers.Single(p => p.ProviderId == "local");
            Assert.That(settings.RequiresApiKey, Is.False);
            Assert.That(settings.SelectedProvider.AuthMethodsText, Is.EqualTo("Sem conta (local)"));
            Assert.That(settings.SaveApiKeyCommand.CanExecute(null), Is.False);

            var withoutVault = new AgentSettingsViewModel(catalog, null, "ext");
            withoutVault.ApiKey = "x";
            Assert.That(withoutVault.SaveApiKeyCommand.CanExecute(null), Is.False);
            Assert.That(withoutVault.CredentialSetupNote, Does.Contain("indisponível"));
        });
    }

    [Test]
    public void TheDesktopHasNoProviderSdkAndAgentTranslationsAreComplete()
    {
        var desktop = typeof(AgentChatViewModel).Assembly;
        Assert.That(desktop.GetReferencedAssemblies().Select(name => name.Name),
            Has.None.Matches<string>(name => name!.Contains("OpenAI", StringComparison.OrdinalIgnoreCase) ||
                                            name.Contains("Anthropic", StringComparison.OrdinalIgnoreCase)));
        const string officialAccountError = "agentError.ChatGptAccountRequired";
        var agentKeys = DesktopLocalizationCatalog.AgentKeys;
        Assert.That(agentKeys, Has.Count.GreaterThan(100));
        Assert.That(agentKeys, Does.Contain(officialAccountError));
        foreach (var language in new[] { "pt-BR", "en", "es", "zh-CN" })
        {
            var localization = new LocalizationViewModel { Language = language };
            foreach (var key in agentKeys)
            {
                Assert.That(localization.HasTranslation(key), Is.True, $"{language}/{key}");
                var text = localization.Resolve(key);
                Assert.That(text, Does.Not.StartWith("[["), $"{language}/{key}");
                if (key == officialAccountError)
                    Assert.That(text, Does.Contain("ChatGPT"), $"{language}/{key}");
                else
                    Assert.That(text, Does.Not.Contain("ChatGPT"), $"{language}/{key}");
            }
        }
    }

    [Test]
    public async Task ContextAndUsageReachTheOriginatingMessageAndDoNotPersistWithConversation()
    {
        await RunOnUiAsync(async () =>
        {
            var provider = new ScriptedAgentProvider("metrics") { Script = (_, _, _) => UsageScript() };
            await using var runtime = new AgentRuntime([provider]);
            var catalog = new FakeAgentCatalog(FakeAgentCatalog.External("metrics", "Métricas") with { SupportsTurnPlan = true });
            var permissions = AgentProviderPermissions.Default("metrics") with { ExternalDestinationConsentAt = DateTimeOffset.UtcNow };
            var tab = new AgentChatTabFixture { Selection = "ação 中文 não salva" };
            await using var chat = new AgentChatViewModel(Services(runtime, catalog, permissions: [permissions]), tab.Capture);
            await chat.Initialization;
            chat.ComposerText = "Olá 世界";
            await chat.ContextMeasurementCompletion;
            Assert.That(chat.ContextMeasurement!.Items.Any(item => item.Kind == AgentAttachmentKind.ActiveFile), Is.True);
            await chat.SendCommand.ExecuteAsync(null);
            var sent = chat.Items.OfType<AgentChatMessageItem>().Single(static item => item.IsUser);
            var snapshot = sent.ContextMeasurement!;
            Assert.That(sent.HasContextMetrics, Is.True);
            Assert.That(snapshot.MessageBytes, Is.EqualTo(System.Text.Encoding.UTF8.GetByteCount("Olá 世界")));
            Assert.That(chat.UsageDetails, Does.Contain("Métricas").And.Contain("12").And.Contain("fixture.usage"));
            Assert.That(chat.ActiveConversation.UsageTurns.Single().Value.Total!.InputTokens, Is.EqualTo(12));
            tab.Selection = "modified buffer";
            chat.ComposerText = "outra mensagem";
            chat.OnWorkspaceContextChanged();
            await chat.ContextMeasurementCompletion;
            Assert.That(sent.ContextMeasurement, Is.SameAs(snapshot));
            Assert.That(chat.ContextMeasurement!.MessageBytes, Is.EqualTo(System.Text.Encoding.UTF8.GetByteCount("outra mensagem")));
            var restored = AgentChatConversation.FromRecord(chat.ActiveConversation.ToRecord(DateTimeOffset.UtcNow), _ => null);
            Assert.That(restored.UsageTurns, Is.Empty);
            Assert.That(restored.Items.OfType<AgentChatMessageItem>().Single(static item => item.IsUser).HasContextMetrics, Is.False);
        });

        static async IAsyncEnumerable<AgentProviderEvent> UsageScript()
        {
            await Task.Yield();
            var usage = new AgentUsageMetrics("fixture", AgentUsageScope.TurnTotal, 0, "fixture.usage", 12, 0);
            yield return new(AgentEventKind.UsageUpdated) { Usage = usage };
            yield return new(AgentEventKind.UsageUpdated) { Usage = usage };
        }
    }

    [Test]
    public async Task ContextPreviewFreezesMutablePermissionListsBeforeDebounce()
    {
        await RunOnUiAsync(async () =>
        {
            const string providerId = "metrics";
            var root = SyntheticPaths.Combine("context-preview", "workspace");
            var files = new MemoryAgentFiles();
            files.AddDirectory(root);
            var exclusions = new List<string>();
            var permissions = AgentProviderPermissions.Default(providerId) with
            {
                ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
                DataSending = new AgentDataSendingPermissions
                {
                    ActiveFile = true,
                    TabMetadata = false,
                    WorkspaceFiles = false,
                },
                Workspace = new AgentWorkspacePermissions { UseFilesFolder = true, Exclusions = exclusions },
                AutomaticContext = new AgentAutomaticContextPermissions { ActiveFile = true, TabMetadata = false },
            };
            await using var runtime = new AgentRuntime([new ScriptedAgentProvider(providerId)]);
            var catalog = new FakeAgentCatalog(FakeAgentCatalog.External(providerId, "Métricas") with { SupportsTurnPlan = true });
            var tab = new AgentChatTabFixture
            {
                WorkspaceFolder = root,
                ActiveFilePath = Path.Combine(root, "query.txt"),
                Selection = "synthetic buffer",
            };
            var services = Services(runtime, catalog, permissions: [permissions]) with
            {
                FileReader = files,
                PathProbe = files,
            };
            await using var chat = new AgentChatViewModel(services, tab.Capture);
            await chat.Initialization;

            chat.OnWorkspaceContextChanged();
            // The preview has captured policy and chips; a later settings-list mutation belongs to the next snapshot.
            exclusions.Add("query.txt");
            await chat.ContextMeasurementCompletion;

            Assert.Multiple(() =>
            {
                Assert.That(chat.ContextMeasurement!.Items.Any(item => item.Kind == AgentAttachmentKind.ActiveFile), Is.True);
                Assert.That(chat.ContextMeasurement.FailedItems, Is.Zero);
            });
        });
    }

    private static AgentApprovalDetails Details(DateTimeOffset expires, AgentToolRisk risk) =>
        new("mongo_update_one", "Produção", "shop", "orders", "{ \"_id\": ObjectId(\"65a1f0c2e4b0a1b2c3d4e5f6\") }",
            "{ \"$set\": { \"status\": \"shipped\" } }", 1, risk, expires);

    private static async IAsyncEnumerable<AgentProviderEvent> Slow(AgentTurnRequest request, Task release,
        [EnumeratorCancellation] CancellationToken token)
    {
        var id = AgentMessageId.New();
        yield return new(AgentEventKind.MessageStarted, MessageId: id);
        yield return new(AgentEventKind.MessageDelta, "início ", MessageId: id);
        await release.WaitAsync(token);
        yield return new(AgentEventKind.MessageDelta, "fim", MessageId: id);
        yield return new(AgentEventKind.MessageCompleted, MessageId: id);
    }

    private static async IAsyncEnumerable<AgentProviderEvent> AskApproval(ScriptedAgentSession session, AgentApprovalId approvalId,
        string modelText, [EnumeratorCancellation] CancellationToken token)
    {
        var id = AgentMessageId.New();
        yield return new(AgentEventKind.MessageStarted, MessageId: id);
        yield return new(AgentEventKind.MessageDelta, modelText, MessageId: id);
        yield return new(AgentEventKind.MessageCompleted, MessageId: id);
        yield return new(AgentEventKind.ApprovalRequested, ApprovalId: approvalId);
        await session.DecisionReceived.Task.WaitAsync(token);
    }
}
