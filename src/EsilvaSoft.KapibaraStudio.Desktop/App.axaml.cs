using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EsilvaSoft.KapibaraStudio.Desktop;

public partial class App : Avalonia.Application
{
#if ENABLE_CLAUDE_CODE_PANEL
    public static bool IsClaudeCodeIntegrationEnabled => true;
#else
    public static bool IsClaudeCodeIntegrationEnabled => false;
#endif

    /// <summary>
    /// Legacy opaque OS-vault slot from the former direct Anthropic API provider. Retained so previously stored
    /// credentials are not deleted or reassigned; the Claude panel no longer reads or writes this slot.
    /// </summary>
    public static SecretReference ClaudeApiKeySlot { get; } = new(Guid.ParseExact("c3a1d0e6b7f24f0e9a5c8d21e4b7f613", "N"));

    private ServiceProvider? _serviceProvider;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime)
        {
            base.OnFrameworkInitializationCompleted();
            return;
        }
        var services = new ServiceCollection();
        var workspacePaths = new LocalWorkspacePathResolver();
        services.AddSingleton<ILocalWorkspacePaths>(workspacePaths);
        services.AddKapibaraStudioInfrastructure(workspacePaths.GetDatabasePath());
        services.AddKapibaraStudioLocalAiInfrastructure();
        // The chat captures the Files panel folder on the UI thread (read notice and session start) and passes it in
        // AgentSessionOptions.WorkingDirectory; nothing in the agent platform reads UI state by itself.
        AddDesktopAgentServices(services, workspacePaths, DebugLogDirectoryForDesktop(new LocalDiagnosticLogDirectoryResolver()));
        services.AddSingleton<WorkspaceService>();
        services.AddSingleton<WorkspaceViewModel>();
        _serviceProvider = services.BuildServiceProvider();
        // Releases an idle local model when GPU budget or physical memory runs short; never during a generation.
        _serviceProvider.GetService<LocalModelMemoryPressureMonitor>()?.Start();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = _serviceProvider.GetRequiredService<WorkspaceViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    internal Task DisposeDesktopServicesAsync() =>
        DisposeDesktopServicesAsync(Interlocked.Exchange(ref _serviceProvider, null));

    internal static async Task DisposeDesktopServicesAsync(ServiceProvider? services)
    {
        if (services is null) return;
        try
        {
            if (services.GetService<AgentProviderAvailabilityService>() is { } availability)
                await availability.StopAsync().ConfigureAwait(false);
        }
        finally
        {
            await services.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Agent platform of the Desktop composition root, after <c>AddKapibaraStudioInfrastructure</c> (which already composed
    /// <see cref="IAgentRuntime"/> and the shared <see cref="IAgentToolRegistry"/>, closed at exposure stage None).
    /// Public so composition tests exercise exactly this code. Nothing here opens a connection, reads the vault or
    /// awaits: without a stored API Key, network or reachable service each provider only reports itself unavailable
    /// with a safe code through the same runtime/catalog (AC-15).
    /// </summary>
    public static void AddDesktopAgentServices(IServiceCollection services, ILocalWorkspacePaths workspacePaths, string? debugLogDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(workspacePaths);
        services.TryAddSingleton<IExternalUriLauncher, LocalExternalUriLauncher>();
#if DEBUG
        services.AddKapibaraStudioOpenAiAgentProvider();
#if ENABLE_CLAUDE_CODE_PANEL
        // All Claude panel traffic uses the user's own official Claude Code binary (ADR-053). Its built-in
        // authentication methods and billing are managed by Claude Code; this composition never reads the legacy key.
        // Lazy: nothing is located, started or authenticated until the user checks the status or opens a session.
        // No WorkspaceDirectory delegate: the provider never reads UI state later; the folder arrives only as the
        // per-session snapshot in AgentSessionOptions.WorkingDirectory (null = dedicated folder, reads ask approval).
        // Product tools (ADR-056) reach the CLI only through the per-session MCP channel composed by the infrastructure
        // (lazy: nothing starts until a turn needs it). The input budget covers the message plus the resolved chips.
        services.AddKapibaraStudioClaudeCodeAgentProvider(
            new ClaudeCodeAgentProviderOptions
            {
                MaxUserInputChars = AgentAttachmentResolver.MaximumMessageBytes,
                DebugLogDirectory = debugLogDirectory,
            },
            static provider => provider.GetService<IAgentMcpChannelProvisioner>());
#endif
        services.AddKapibaraStudioCodexSubscriptionAgentProvider(new CodexSubscriptionAgentProviderOptions(
            Path.Combine(Path.GetDirectoryName(workspacePaths.GetDatabasePath())!, "codex-subscription")));
#else
        // Infrastructure registers the local agent for other hosts. Release exposes only the existing local
        // provider plus Copilot, consistently to the runtime, catalog, settings and availability checks.
        services.RemoveAll<IAgentProvider>();
        services.AddSingleton<IAgentProvider>(provider => provider.GetRequiredService<LocalAgentProvider>());
#endif
        // Copilot shares the official CLI account and its explicitly refreshed eligible-model catalog.
        services.AddKapibaraStudioCopilotSubscriptionAgentProvider();
        // Production, provider-neutral view for the chat UI (AC-04/AC-09): built only from the shared
        // AgentProviderCatalog/capabilities, with no branch by provider brand.
        // The family map is display data only; nothing branches on provider brand.
        services.AddSingleton<IAgentProviderCatalog>(
            provider => new DesktopAgentProviderCatalog(provider.GetRequiredService<AgentProviderCatalog>(),
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [OpenAiAgentProvider.Id] = "OpenAI",
                    [LocalAgentProvider.Id] = "IA local",
#if ENABLE_CLAUDE_CODE_PANEL
                    [ClaudeCodeAgentProvider.Id] = "Claude",
#endif
                    ["codex-subscription"] = "OpenAI",
                    [CopilotSubscriptionAgentProvider.Id] = "GitHub Copilot",
                },
                new HashSet<string>(StringComparer.Ordinal) { "codex-subscription" }));
        // Official account handlers declare policy and operations individually. The dispatcher is provider-neutral;
        // startup, Testar conexão and retry share it without a brand switch or a second authentication flow.
#if ENABLE_CLAUDE_CODE_PANEL
        services.AddSingleton<ClaudeCodeAccountHandler>();
#endif
        services.AddSingleton<CopilotAccountHandler>();
#if DEBUG
        services.AddSingleton<CodexAccountHandler>();
#endif
#if ENABLE_CLAUDE_CODE_PANEL
        services.AddSingleton<IAgentAccountHandler>(provider => provider.GetRequiredService<ClaudeCodeAccountHandler>());
#endif
        services.AddSingleton<IAgentAccountHandler>(provider => provider.GetRequiredService<CopilotAccountHandler>());
#if DEBUG
        services.AddSingleton<IAgentAccountHandler>(provider => provider.GetRequiredService<CodexAccountHandler>());
#endif
#if ENABLE_CLAUDE_CODE_PANEL
        services.AddSingleton<IAgentCliAccountPresentationHandler>(provider => provider.GetRequiredService<ClaudeCodeAccountHandler>());
#endif
        services.AddSingleton<IAgentCliAccountPresentationHandler>(provider => provider.GetRequiredService<CopilotAccountHandler>());
#if DEBUG
        services.AddSingleton<IAgentCliAccountPresentationHandler>(provider => provider.GetRequiredService<CodexAccountHandler>());
#endif
        services.AddSingleton<DesktopAgentAccountManager>();
        services.AddSingleton<IAgentAccountManager>(provider => provider.GetRequiredService<DesktopAgentAccountManager>());
        services.AddSingleton<IAgentCliAccountPresentation>(provider => provider.GetRequiredService<DesktopAgentAccountManager>());
        // The only write path for provider keys: the same vault slots the adapters resolve. The slot map is the
        // composition root's data; the store itself never branches on a provider brand.
        services.AddSingleton<IAgentApiKeyStore>(provider => new DesktopAgentApiKeyStore(
            provider.GetRequiredService<ISecretStore>(),
            new Dictionary<string, SecretReference>(StringComparer.Ordinal)
            {
#if DEBUG
                [OpenAiAgentProvider.Id] = OpenAiAgentProviderOptions.DefaultCredentialReference,
#endif
            }));
        services.AddSingleton<DesktopAgentWorkspaceContextSource>();
        services.AddSingleton<IAgentWorkspaceContextSource>(provider => provider.GetRequiredService<DesktopAgentWorkspaceContextSource>());
        services.AddSingleton<AgentEditProposalStore>();
        services.AddSingleton<IAgentEditProposalSink>(provider => provider.GetRequiredService<AgentEditProposalStore>());
        services.AddSingleton<DesktopAgentToolConfirmationPrompt>();
        services.AddSingleton<IAgentToolConfirmationPrompt>(provider => provider.GetRequiredService<DesktopAgentToolConfirmationPrompt>());
        services.AddSingleton(provider => new AgentProviderAvailabilityService(
            provider.GetRequiredService<IAgentProviderCatalog>(),
            accounts: provider.GetRequiredService<IAgentAccountManager>()));
        // Resolved only when the user first opens the AI Agent panel. Approval details come from the write approval
        // coordinator composed by the infrastructure. This is separate from DesktopAgentToolConfirmationPrompt,
        // which handles one-call confirmations for Copilot's read tools and workspace context.
        services.AddSingleton(provider => new AgentChatServicesFactory(() => new AgentChatServices(
            provider.GetRequiredService<IAgentRuntime>(),
            provider.GetRequiredService<IAgentProviderCatalog>(),
            provider.GetRequiredService<IAgentContextProvider>(),
            ApprovalDetails: provider.GetRequiredService<IAgentApprovalDetailsSource>(),
            Credentials: provider.GetRequiredService<IAgentApiKeyStore>(),
            AccountManager: provider.GetRequiredService<IAgentAccountManager>())
        {
            Conversations = provider.GetRequiredService<IAgentConversationRepository>(),
            Permissions = provider.GetRequiredService<IAgentProviderPermissionsRepository>(),
            McpChannels = provider.GetRequiredService<IAgentMcpChannelProvisioner>(),
            FileReader = provider.GetRequiredService<IAgentBoundedFileReader>(),
            PathProbe = provider.GetRequiredService<IAgentWorkspacePathProbe>(),
            FileCatalog = provider.GetRequiredService<IAgentWorkspaceFileCatalog>(),
            Proposals = provider.GetRequiredService<AgentEditProposalStore>(),
            Confirmations = provider.GetRequiredService<DesktopAgentToolConfirmationPrompt>(),
            Availability = provider.GetRequiredService<AgentProviderAvailabilityService>(),
            CliPresentation = provider.GetRequiredService<IAgentCliAccountPresentation>(),
            CopilotCliConfiguration = provider.GetRequiredService<ICopilotCliConfiguration>(),
        }, provider.GetRequiredService<AgentProviderAvailabilityService>())
        {
            CopilotCliConfiguration = provider.GetRequiredService<ICopilotCliConfiguration>(),
        });
    }

    internal static string? DebugLogDirectoryForDesktop(IDiagnosticLogDirectoryResolver resolver)
    {
#if DEBUG
        ArgumentNullException.ThrowIfNull(resolver);
        return resolver.Resolve();
#else
        return null;
#endif
    }

    private static async Task<AgentAccountStatus> CheckClaudeCodeAsync(ClaudeCodeAgentProvider provider, CancellationToken cancellationToken)
    {
        var installation = await provider.DetectAsync(cancellationToken).ConfigureAwait(false);
        var install = ClaudeCodeAccountHandler.MapInstall(installation.State);
        var version = installation.Version?.ToString();
        if (install != AgentAccountInstallState.Installed)
        {
            return new AgentAccountStatus(install, version, AgentAccountAuthState.NotChecked, ExecutablePath: installation.ExecutablePath);
        }

        ClaudeCodeAuthStatus auth;
        try
        {
            auth = await provider.GetAuthenticationStatusAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            auth = new ClaudeCodeAuthStatus(ClaudeCodeAuthKind.Unreadable);
        }

        return ClaudeCodeAccountHandler.Map(auth, version, installation.ExecutablePath);
    }

    private static async Task<AgentAccountCommandResult> SignInClaudeCodeAsync(ClaudeCodeAgentProvider provider, CancellationToken cancellationToken) =>
        ClaudeCodeAccountHandler.Map(await provider.LoginAsync(cancellationToken).ConfigureAwait(false));

    private static async Task<AgentAccountCommandResult> SignOutClaudeCodeAsync(ClaudeCodeAgentProvider provider, CancellationToken cancellationToken) =>
        ClaudeCodeAccountHandler.Map(await provider.LogoutAsync(userConfirmedGlobalLogout: true, cancellationToken).ConfigureAwait(false));

    // Provider-bound async operations stay inside the composition boundary; dispatch uses Application ports.
    private static async Task<AgentAccountStatus> CheckCopilotAsync(CopilotSubscriptionAgentProvider provider, CancellationToken token)
    {
        try
        {
            var account = await provider.CheckAccountAndModelsAsync(token).ConfigureAwait(false);
            var install = account.State switch
            {
                CopilotAccountState.Unavailable => AgentAccountInstallState.CheckFailed,
                CopilotAccountState.CliNotInstalled => AgentAccountInstallState.NotFound,
                _ => AgentAccountInstallState.Installed,
            };
            return MapCopilot(account, install);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { return new AgentAccountStatus(AgentAccountInstallState.CheckFailed, null, AgentAccountAuthState.Unreadable); }
    }

    private static async Task<AgentAccountCommandResult> SignInCopilotAsync(CopilotSubscriptionAgentProvider provider, CancellationToken token)
    {
        try { return MapCopilotCommand(await provider.LoginAsync(token).ConfigureAwait(false)); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { return new AgentAccountCommandResult(AgentAccountCommandOutcome.StartFailed, await CheckCopilotAsync(provider, token).ConfigureAwait(false)); }
    }

    private static async Task<AgentAccountCommandResult> SignOutCopilotAsync(CopilotSubscriptionAgentProvider provider, CancellationToken token)
    {
        try { return MapCopilotCommand(await provider.LogoutAsync(userConfirmedGlobalLogout: true, token).ConfigureAwait(false)); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { return new AgentAccountCommandResult(AgentAccountCommandOutcome.StartFailed, await CheckCopilotAsync(provider, token).ConfigureAwait(false)); }
    }

    private static AgentAccountStatus MapCopilot(CopilotAccountStatus account, AgentAccountInstallState install) =>
        new(account.CliAvailability switch
        {
            CopilotCliAvailability.NotFound => AgentAccountInstallState.NotFound,
            CopilotCliAvailability.InvalidPath => AgentAccountInstallState.InvalidPath,
            CopilotCliAvailability.UnsupportedExecutable => AgentAccountInstallState.UnsupportedExecutable,
            CopilotCliAvailability.NotExecutable => AgentAccountInstallState.NotExecutable,
            CopilotCliAvailability.ProbeFailed => AgentAccountInstallState.CheckFailed,
            _ => install,
        }, null, account.CliAvailability is not (null or CopilotCliAvailability.Available)
            ? AgentAccountAuthState.NotChecked : account.State switch
        {
            CopilotAccountState.Subscription => AgentAccountAuthState.Subscription,
            CopilotAccountState.NotLoggedIn => AgentAccountAuthState.SignedOut,
            CopilotAccountState.OtherAuthentication => AgentAccountAuthState.UnsupportedMethod,
            CopilotAccountState.CliNotInstalled => AgentAccountAuthState.NotChecked,
            _ => AgentAccountAuthState.Unreadable,
        });

    private static AgentAccountCommandResult MapCopilotCommand(CopilotAccountCommandResult result) => new(
        result.State switch
        {
            CopilotAccountCommandState.Completed => AgentAccountCommandOutcome.Completed,
            CopilotAccountCommandState.StillRunning => AgentAccountCommandOutcome.StillRunning,
            CopilotAccountCommandState.CommandFailed => AgentAccountCommandOutcome.CommandFailed,
            CopilotAccountCommandState.RuntimeUnavailable => AgentAccountCommandOutcome.ExecutableUnavailable,
            CopilotAccountCommandState.NoVisibleTerminal => AgentAccountCommandOutcome.NoVisibleTerminal,
            _ => AgentAccountCommandOutcome.StartFailed,
        }, result.Account is { } account ? MapCopilot(account, AgentAccountInstallState.Installed) : null);

    private static async Task<AgentAccountStatus> CheckCodexAsync(CodexSubscriptionAgentProvider provider, CancellationToken token)
    {
        try
        {
            var status = await provider.GetSubscriptionStatusAsync(token).ConfigureAwait(false);
            return new AgentAccountStatus(AgentAccountInstallState.Installed, null, status.State switch
            {
                CodexSubscriptionState.Authenticated => AgentAccountAuthState.Subscription,
                CodexSubscriptionState.SignedOut => AgentAccountAuthState.SignedOut,
                CodexSubscriptionState.OtherAuthentication => AgentAccountAuthState.UnsupportedMethod,
                _ => AgentAccountAuthState.Unreadable,
            }, status.State == CodexSubscriptionState.Authenticated ? status.PlanType : null);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { return new AgentAccountStatus(AgentAccountInstallState.CheckFailed, null, AgentAccountAuthState.Unreadable); }
    }

    private static Task<AgentAccountCommandResult> SignInCodexAsync(CodexSubscriptionAgentProvider provider,
        IExternalUriLauncher browser, CancellationToken token) =>
        SignInCodexWithBrowserAsync(provider.LoginAsync, cancellationToken => CheckCodexAsync(provider, cancellationToken), browser, token);

    internal static async Task<AgentAccountCommandResult> SignInCodexWithBrowserAsync(
        Func<Func<Uri, CancellationToken, Task>, CancellationToken, Task<bool>> login,
        Func<CancellationToken, Task<AgentAccountStatus>> check,
        IExternalUriLauncher browser, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(login);
        ArgumentNullException.ThrowIfNull(check);
        ArgumentNullException.ThrowIfNull(browser);
        token.ThrowIfCancellationRequested();
        try
        {
            var completed = await login(browser.OpenAsync, token).ConfigureAwait(false);
            return new AgentAccountCommandResult(completed ? AgentAccountCommandOutcome.Completed : AgentAccountCommandOutcome.StartFailed,
                await check(token).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { return new AgentAccountCommandResult(AgentAccountCommandOutcome.StartFailed, await check(token).ConfigureAwait(false)); }
    }

    private static async Task<AgentAccountCommandResult> SignOutCodexAsync(CodexSubscriptionAgentProvider provider, CancellationToken token)
    {
        try
        {
            await provider.LogoutAsync(confirmed: true, token).ConfigureAwait(false);
            return new AgentAccountCommandResult(AgentAccountCommandOutcome.Completed,
                await CheckCodexAsync(provider, token).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception) { return new AgentAccountCommandResult(AgentAccountCommandOutcome.StartFailed, await CheckCodexAsync(provider, token).ConfigureAwait(false)); }
    }

    /// <summary>Adapts Claude Code's official account and workspace policy to the shared contracts.</summary>
    public sealed class ClaudeCodeAccountHandler(ClaudeCodeAgentProvider provider) :
        IAgentAccountHandler, IAgentCliAccountPresentationHandler
    {
        private readonly ClaudeCodeAgentProvider _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        public string ProviderId => ClaudeCodeAgentProvider.Id;
        public AgentAccountCheckPolicy CheckPolicy { get; } = new(SupportsAutomaticCheck: true, MayUseNetwork: false);
        public AgentCliProviderProfile Profile { get; } = new(
            CliName: "Claude Code", RecipientName: "Anthropic", SignInCommand: "claude auth login",
            TranscriptLocation: "~/.claude/projects", CredentialLocation: "~/.claude/.credentials.json", ConfigLocation: "~/.claude");

        public Task<AgentAccountStatus> CheckAsync(CancellationToken cancellationToken) =>
            CheckClaudeCodeAsync(_provider, cancellationToken);
        public Task<AgentAccountCommandResult> SignInAsync(CancellationToken cancellationToken) =>
            SignInClaudeCodeAsync(_provider, cancellationToken);
        public Task<AgentAccountCommandResult> SignOutAsync(bool userConfirmedGlobalSignOut, CancellationToken cancellationToken)
        {
            if (!userConfirmedGlobalSignOut) throw new InvalidOperationException("O logout é global e exige confirmação explícita.");
            return SignOutClaudeCodeAsync(_provider, cancellationToken);
        }
        /// <summary>
        /// The provider's own working-directory decision for the candidate captured in the UI
        /// (<see cref="ClaudeCodeAgentProvider.PreviewWorkingDirectory"/>): synchronous, no process, and exactly what
        /// CreateSessionAsync uses with the same AgentSessionOptions.WorkingDirectory.
        /// </summary>
        public AgentCliReadScope DescribeReadScope(string? candidateWorkspace)
        {
            var candidate = string.IsNullOrWhiteSpace(candidateWorkspace) ? null : candidateWorkspace;
            ClaudeCodeWorkingDirectoryPreview preview;
            try
            {
                preview = _provider.PreviewWorkingDirectory(candidate);
            }
            catch (ClaudeCodeUnavailableException)
            {
                return new AgentCliReadScope(candidate, null, false, AgentCliReadScopeRejection.ConfigurationInvalid, DedicatedDirectoryUsable: false);
            }

            return new AgentCliReadScope(candidate, preview.Directory,
                preview.Kind == ClaudeCodeWorkingDirectoryKind.Workspace,
                preview.Rejection switch
                {
                    ClaudeCodeWorkspaceRejection.None => AgentCliReadScopeRejection.None,
                    ClaudeCodeWorkspaceRejection.NotProvided => AgentCliReadScopeRejection.NotProvided,
                    ClaudeCodeWorkspaceRejection.InvalidPath => AgentCliReadScopeRejection.InvalidPath,
                    ClaudeCodeWorkspaceRejection.NotFound => AgentCliReadScopeRejection.NotFound,
                    ClaudeCodeWorkspaceRejection.Unreadable => AgentCliReadScopeRejection.Unreadable,
                    ClaudeCodeWorkspaceRejection.VolumeRoot => AgentCliReadScopeRejection.VolumeRoot,
                    ClaudeCodeWorkspaceRejection.UserProfile => AgentCliReadScopeRejection.UserProfile,
                    _ => AgentCliReadScopeRejection.ProtectedArea,
                },
                preview.ProtectedArea switch
                {
                    ClaudeCodeProtectedArea.AppData => AgentCliProtectedArea.AppData,
                    ClaudeCodeProtectedArea.Database => AgentCliProtectedArea.Database,
                    ClaudeCodeProtectedArea.ClaudeConfig => AgentCliProtectedArea.CliConfig,
                    ClaudeCodeProtectedArea.SshKeys => AgentCliProtectedArea.SshKeys,
                    _ => AgentCliProtectedArea.None,
                },
                preview.Relation switch
                {
                    ClaudeCodeProtectedRelation.SameOrInside => AgentCliProtectedRelation.SameOrInside,
                    ClaudeCodeProtectedRelation.Contains => AgentCliProtectedRelation.Contains,
                    _ => AgentCliProtectedRelation.None,
                },
                preview.DedicatedDirectoryUsable);
        }

        internal static AgentAccountInstallState MapInstall(ClaudeCodeInstallationState state) => state switch
        {
            ClaudeCodeInstallationState.Found => AgentAccountInstallState.Installed,
            ClaudeCodeInstallationState.NotFound => AgentAccountInstallState.NotFound,
            ClaudeCodeInstallationState.UnsupportedExecutable => AgentAccountInstallState.UnsupportedExecutable,
            ClaudeCodeInstallationState.VersionTooLow => AgentAccountInstallState.VersionTooLow,
            ClaudeCodeInstallationState.VersionUnreadable => AgentAccountInstallState.VersionUnreadable,
            ClaudeCodeInstallationState.ProbeTimedOut => AgentAccountInstallState.TimedOut,
            _ => AgentAccountInstallState.CheckFailed,
        };

        internal static AgentAccountStatus Map(ClaudeCodeAuthStatus auth, string? version, string? executablePath) => new(
            AgentAccountInstallState.Installed, version,
            auth.Kind switch
            {
                ClaudeCodeAuthKind.Subscription => AgentAccountAuthState.Subscription,
                ClaudeCodeAuthKind.NotLoggedIn => AgentAccountAuthState.SignedOut,
                ClaudeCodeAuthKind.ApiKey => AgentAccountAuthState.ApiKey,
                ClaudeCodeAuthKind.ApiKeyHelper => AgentAccountAuthState.ApiKeyHelper,
                ClaudeCodeAuthKind.EnvironmentToken => AgentAccountAuthState.EnvironmentToken,
                ClaudeCodeAuthKind.CloudProvider => AgentAccountAuthState.CloudProvider,
                ClaudeCodeAuthKind.BlockedEnvironment => AgentAccountAuthState.BlockedEnvironment,
                ClaudeCodeAuthKind.UnsupportedMethod => AgentAccountAuthState.UnsupportedMethod,
                _ => AgentAccountAuthState.Unreadable,
            },
            // Allowlisted tokens only: the tier ("pro") and the *name* of the variable or key source.
            auth.Kind == ClaudeCodeAuthKind.Subscription ? auth.SubscriptionType : null,
            auth.EnvironmentVariableName ?? auth.ApiKeySource,
            executablePath);

        internal static AgentAccountCommandResult Map(ClaudeCodeAccountCommandResult result) => new(
            result.State switch
            {
                ClaudeCodeAccountCommandState.Completed => AgentAccountCommandOutcome.Completed,
                ClaudeCodeAccountCommandState.StillRunning => AgentAccountCommandOutcome.StillRunning,
                ClaudeCodeAccountCommandState.ExecutableUnavailable => AgentAccountCommandOutcome.ExecutableUnavailable,
                ClaudeCodeAccountCommandState.NoVisibleTerminal => AgentAccountCommandOutcome.NoVisibleTerminal,
                ClaudeCodeAccountCommandState.CommandFailed => AgentAccountCommandOutcome.CommandFailed,
                _ => AgentAccountCommandOutcome.StartFailed,
            },
            result.AuthStatus is { } auth ? Map(auth, null, null) : null);
    }

    /// <summary>Experimental official Codex App Server account operations, always initiated explicitly.</summary>
    public sealed class CodexAccountHandler(CodexSubscriptionAgentProvider provider, IExternalUriLauncher browser) :
        IAgentAccountHandler, IAgentCliAccountPresentationHandler
    {
        private readonly CodexSubscriptionAgentProvider _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        private readonly IExternalUriLauncher _browser = browser ?? throw new ArgumentNullException(nameof(browser));
        public string ProviderId => CodexSubscriptionAgentProvider.Id;
        public AgentAccountCheckPolicy CheckPolicy { get; } = new(
            SupportsAutomaticCheck: false, MayUseNetwork: true, MayShowCredentialDialog: true);
        public AgentCliProviderProfile Profile { get; } = new(
            CliName: "Codex App Server", RecipientName: "ChatGPT", SignInCommand: "Sign in through Codex App Server",
            TranscriptLocation: "Codex App Server managed session", CredentialLocation: "OS keyring (Codex-managed)",
            ConfigLocation: "KapibaraStudio private CODEX_HOME", UsesBrowserAppServerLogin: true);

        public AgentCliReadScope DescribeReadScope(string? candidateWorkspace) => AgentCliReadScope.None;
        public Task<AgentAccountStatus> CheckAsync(CancellationToken cancellationToken) => CheckCodexAsync(_provider, cancellationToken);
        public Task<AgentAccountCommandResult> SignInAsync(CancellationToken cancellationToken) => SignInCodexAsync(_provider, _browser, cancellationToken);
        public Task<AgentAccountCommandResult> SignOutAsync(bool userConfirmedGlobalSignOut, CancellationToken cancellationToken)
        {
            if (!userConfirmedGlobalSignOut) throw new InvalidOperationException("O logout global exige confirmação explícita.");
            return SignOutCodexAsync(_provider, cancellationToken);
        }
    }

    /// <summary>Official Copilot account/model discovery; Linux keyring inspection stays an explicit action.</summary>
    public sealed class CopilotAccountHandler(CopilotSubscriptionAgentProvider provider) :
        IAgentAccountHandler, IAgentCliAccountPresentationHandler
    {
        private readonly CopilotSubscriptionAgentProvider _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        public string ProviderId => CopilotSubscriptionAgentProvider.Id;
        public AgentAccountCheckPolicy CheckPolicy { get; } = new(
            SupportsAutomaticCheck: OperatingSystem.IsWindows(), MayUseNetwork: true,
            MayShowCredentialDialog: OperatingSystem.IsLinux());
        public AgentCliProviderProfile Profile { get; } = new(
            CliName: "GitHub Copilot CLI", RecipientName: "GitHub Copilot", SignInCommand: "copilot login",
            TranscriptLocation: "~/.copilot/session-state (managed by Copilot CLI)",
            CredentialLocation: "Windows Credential Manager; Linux libsecret keyring; local config fallback may be offered",
            ConfigLocation: "Copilot CLI managed configuration", SignOutMessageKey: "agentCliCopilotSignOutMessage",
            CredentialNoticeKey: "agentCliCopilotCredentialNotice", SubscriptionReadyMessageKey: "agentCliCopilotAccountChecked",
            SignInCompletedMessageKey: "agentCliCopilotAccountChecked");

        public AgentCliReadScope DescribeReadScope(string? candidateWorkspace) => AgentCliReadScope.None;
        public Task<AgentAccountStatus> CheckAsync(CancellationToken cancellationToken) => CheckCopilotAsync(_provider, cancellationToken);
        public Task<AgentAccountCommandResult> SignInAsync(CancellationToken cancellationToken) => SignInCopilotAsync(_provider, cancellationToken);
        public Task<AgentAccountCommandResult> SignOutAsync(bool userConfirmedGlobalSignOut, CancellationToken cancellationToken)
        {
            if (!userConfirmedGlobalSignOut) throw new InvalidOperationException("O logout global do Copilot exige confirmação explícita.");
            return SignOutCopilotAsync(_provider, cancellationToken);
        }
    }
}
