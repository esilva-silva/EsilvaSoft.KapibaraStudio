using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Local inference and tool adapter over the single <see cref="ILocalAiModelService"/> owner. It has no network or
/// native tools. Tool requests are only submitted to the shared runtime/registry; this provider never accesses MongoDB.
/// Each turn owns cancellation, and sessions keep only transient, non-reasoning model messages in memory.
/// </summary>
public sealed class LocalAgentProvider : IAgentProvider
{
    public const string GenerationUsageSource = "kapibara.local-generation";
    public const string Id = "local";
    private const int DefaultTokens = 256;
    private const int MaximumContextChars = 65_536;
    private static readonly AgentProviderCapabilities DeclaredCapabilities = new()
    {
        Chat = true, Streaming = true, ToolCalling = true, Sessions = true, TurnPlan = true,
        ModelSelection = true, CodeProposals = true, Reasoning = true,
        Evidence = AgentCapabilityEvidence.AutomatedContract,
    };

    private readonly ILocalAiModelService _models;
    private readonly IAutocompleteService _autocomplete;
    private readonly IAgentToolRegistry? _tools;
    private readonly LocalAgentProfileCoordinator? _profiles;

    public LocalAgentProvider(ILocalAiModelService models, IAutocompleteService autocomplete, IAgentToolRegistry? tools = null,
        LocalAgentProfileCoordinator? profiles = null)
    {
        _models = models ?? throw new ArgumentNullException(nameof(models));
        _autocomplete = autocomplete ?? throw new ArgumentNullException(nameof(autocomplete));
        _tools = tools;
        _profiles = profiles;
    }

    public string ProviderId => Id;
    public bool IsLocal => true;

    public AgentProviderDescriptor Describe() =>
        new(Id, "IA local", [AgentAuthenticationMethod.None], DeclaredCapabilities);

    public async Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        var availability = await GetAvailabilityAsync(cancellationToken).ConfigureAwait(false);
        var budget = ReasoningBudgetLimits(availability.Model?.Metadata?.Reasoning?.BudgetTokens, availability.Plan.Profile);
        return new AgentProviderStatus(availability.IsAvailable, AgentProviderAuthState.NotRequired,
            availability.Capabilities.ToProviderCapabilities(), availability.Model is { } model ? [model.Name] : [],
            availability.Model?.Name, availability.IsAvailable ? null : availability.Reason.ToString())
        {
            ReasoningDefaultEnabled = availability.Capabilities.Reasoning ? availability.Model?.Metadata?.Reasoning?.DefaultEnabled : null,
            ReasoningDefaultBudgetTokens = budget?.Default,
            ReasoningMinimumBudgetTokens = budget?.Minimum,
            ReasoningMaximumBudgetTokens = budget?.Maximum,
            // Pacotes que sempre pensam (toggle "none") recusam o pedido de desligar; a interface precisa saber antes de enviar.
            ReasoningCanBeDisabled = availability.Capabilities.Reasoning && availability.Model?.Metadata?.Reasoning is { } reasoning
                ? reasoning.Toggle != "none" : null,
        };
    }

    /// <summary>Checks the selected chat model without loading it, opening a file outside the package, or using network.</summary>
    public async Task<LocalAgentAvailability> GetAvailabilityAsync(CancellationToken cancellationToken = default)
    {
        var settings = _autocomplete.Settings;
        if (!settings.LocalAgentEnabled)
            return new(false, LocalAgentUnavailableReason.Disabled, LocalAgentCapabilities.None);
        var plan = await PlanAsync(_profiles, _models, settings, cancellationToken).ConfigureAwait(false);
        if (!plan.IsProfiled && !settings.HasModelSelection(LocalModelRole.Chat))
            return new(false, LocalAgentUnavailableReason.NoModelConfigured, LocalAgentCapabilities.None);
        if (!plan.IsAvailable)
            return new(false, UnavailableReasonOf(plan.Selection.UnavailableReason), LocalAgentCapabilities.None) { Plan = plan };

        LocalModelValidation validation;
        try
        {
            validation = await _models.ValidateModelAsync(
                EffectiveSettings(settings, plan).ResolveModelPath(LocalModelRole.Chat, _models.DefaultDirectory), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new(false, LocalAgentUnavailableReason.ModelMissingOrInvalid, LocalAgentCapabilities.None) { Plan = plan };
        }

        if (validation.Validity != LocalModelValidity.Valid || validation.Model is not { } model)
            return new(false, LocalAgentUnavailableReason.ModelMissingOrInvalid, LocalAgentCapabilities.None) { Plan = plan };

        var localCapabilities = CapabilitiesOf(model, out var contractSupported);
        // A profile without reasoning (Nano) never offers it, whatever the package declares.
        if (plan.Profile?.Reasoning == AgentProfileReasoning.None) localCapabilities = localCapabilities with { Reasoning = false };
        return localCapabilities.FimCodeProposals || localCapabilities.Chat
            ? new(true, LocalAgentUnavailableReason.None, localCapabilities, model.Name, model) { Plan = plan }
            : new(false, contractSupported ? LocalAgentUnavailableReason.ModelMissingOrInvalid
                : LocalAgentUnavailableReason.AgentContractUnsupported, LocalAgentCapabilities.None, model.Name, model) { Plan = plan };
    }

    /// <summary>
    /// Plan of the DirectML profile for these preferences. A loaded agent package keeps the plan it was loaded with;
    /// otherwise the budget is evaluated again before loading. Without a coordinator or a profile, the agent is unprofiled.
    /// </summary>
    private static async Task<LocalAgentProfilePlan> PlanAsync(LocalAgentProfileCoordinator? profiles, ILocalAiModelService models,
        AutocompleteSettings settings, CancellationToken cancellationToken)
    {
        if (profiles is null || !await profiles.IsProfileManagedAsync(settings, cancellationToken).ConfigureAwait(false))
            return LocalAgentProfilePlan.Unprofiled;
        if (profiles.CurrentFor(settings) is { IsProfiled: true, FolderName: { } folder } current && current.IsAvailable
            && models.LoadedModel is { } loaded && string.Equals(FolderOf(loaded.Path), folder, StringComparison.OrdinalIgnoreCase))
            return current;
        return await profiles.EvaluateAsync(settings, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Preferences with the agent folder replaced by the plan's profile package, when they differ.</summary>
    private static AutocompleteSettings EffectiveSettings(AutocompleteSettings settings, LocalAgentProfilePlan plan) =>
        plan is { IsProfiled: true, FolderName: { } folder }
            ? settings with { ChatModel = folder, DewRoute = plan.Selection.DewRoute }
            : settings;

    private static string FolderOf(string path) => Path.GetFileName(Path.TrimEndingDirectorySeparator(path));

    private static LocalAgentUnavailableReason UnavailableReasonOf(AgentProfileUnavailableReason reason) => reason switch
    {
        AgentProfileUnavailableReason.DirectMlUnavailable => LocalAgentUnavailableReason.DirectMlUnavailable,
        AgentProfileUnavailableReason.NoProfileInstalled or AgentProfileUnavailableReason.OverrideNotInstalled => LocalAgentUnavailableReason.ProfileNotInstalled,
        _ => LocalAgentUnavailableReason.InsufficientGpuMemory,
    };

    /// <summary>Turn error code of an unavailable plan; each has a localized message in the panel.</summary>
    private static string ErrorCodeOf(AgentProfileUnavailableReason reason) => reason switch
    {
        AgentProfileUnavailableReason.DirectMlUnavailable => "LocalDirectMlUnavailable",
        AgentProfileUnavailableReason.NoProfileInstalled or AgentProfileUnavailableReason.OverrideNotInstalled => "LocalProfileNotInstalled",
        _ => "LocalGpuMemoryInsufficient",
    };

    /// <summary>Reasoning budget limits offered to the panel: the package's, capped by a short-reasoning profile.</summary>
    private static LocalModelReasoningBudget? ReasoningBudgetLimits(LocalModelReasoningBudget? package, AgentModelProfile? profile)
    {
        if (package is null || profile is not { Reasoning: AgentProfileReasoning.ShortSwitchable, ReasoningBudgetTokens: > 0 } shortProfile) return package;
        var maximum = Math.Min(package.Maximum, shortProfile.ReasoningBudgetTokens);
        var minimum = Math.Min(package.Minimum, maximum);
        return new(Math.Clamp(package.Default, minimum, maximum), minimum, maximum);
    }

    /// <summary>
    /// O que um pacote validado oferece ao agente local, só pelo que ele declara: agente com tools (pacote Qwen3 com
    /// bloco agent e contrato conhecido) e/ou propostas FIM. É a mesma regra da disponibilidade, exposta para que a
    /// seleção de modelo liste apenas pacotes que o agente consegue usar.
    /// </summary>
    public static LocalAgentCapabilities CapabilitiesOf(LocalModelDefinition model, out bool contractSupported)
    {
        ArgumentNullException.ThrowIfNull(model);
        var capabilities = model.Capabilities;
        // Um contrato declarado e desconhecido significa que o pacote espera outro prompt: não é servido como agente.
        // Ausência do campo mantém pacotes anteriores carregáveis (só o gate estrito do laboratório o exige).
        var family = AgentPromptFamilies.ForPromptFormat(model.PromptFormat);
        contractSupported = model.Metadata?.AgentContract is not { } contract ||
            family is not null && string.Equals(contract, family.ContractId, StringComparison.Ordinal);
        var proposals = capabilities.HasFlag(LocalModelCapabilities.Fim) && capabilities.HasFlag(LocalModelCapabilities.Chat);
        var agent = capabilities.HasFlag(LocalModelCapabilities.Agent) && capabilities.HasFlag(LocalModelCapabilities.Tools) &&
            capabilities.HasFlag(LocalModelCapabilities.Chat) && model.Metadata?.Agent is not null &&
            family is not null && contractSupported;
        var reasoning = agent && capabilities.HasFlag(LocalModelCapabilities.Reasoning) && model.Metadata?.Reasoning is { Supported: true };
        return new LocalAgentCapabilities(proposals, Chat: agent, ToolCalling: agent, Sessions: agent, TurnPlan: agent, Reasoning: reasoning);
    }

    /// <summary>True quando o pacote pode ser escolhido para o agente local (com tools ou só com propostas FIM).</summary>
    public static bool CanServeAgent(LocalModelDefinition model) =>
        CapabilitiesOf(model, out _) is { Chat: true } or { FimCodeProposals: true };

    public async Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        var availability = await GetAvailabilityAsync(cancellationToken).ConfigureAwait(false);
        if (!availability.IsAvailable) throw Unavailable(availability.Reason);
        if (!string.IsNullOrEmpty(options.ModelId) &&
            !string.Equals(options.ModelId, availability.Model?.Id, StringComparison.Ordinal) &&
            !string.Equals(options.ModelId, availability.Model?.Name, StringComparison.Ordinal))
            throw new ArgumentException("O modelo local é escolhido nas preferências de IA, não pela sessão.", nameof(options));
        var session = new Session(_models, _autocomplete, _tools, availability.Model!, _profiles);
        session.RestoreHistory(options.LocalHistory, availability.Plan.Selection.ContextTokens > 0
            ? availability.Plan.Selection.ContextTokens : _autocomplete.Settings.ContextTokens);
        return session;
    }

    private static LocalModelUnavailableException Unavailable(LocalAgentUnavailableReason reason) => reason switch
    {
        LocalAgentUnavailableReason.NoModelConfigured => new("Nenhum modelo local selecionado para o agente.")
            { UnavailableReason = LocalModelUnavailableReason.NoModelConfigured },
        LocalAgentUnavailableReason.ModelMissingOrInvalid => new("O modelo local selecionado está ausente ou não declara suporte a agente.")
            { UnavailableReason = LocalModelUnavailableReason.ModelInvalid },
        LocalAgentUnavailableReason.AgentContractUnsupported => new("O modelo local selecionado declara um contrato de agente que esta versão não conhece.")
            { UnavailableReason = LocalModelUnavailableReason.ModelInvalid },
        LocalAgentUnavailableReason.DirectMlUnavailable => new("O agente local usa DirectML, indisponível neste sistema; não há alternativa em CPU.")
            { UnavailableReason = LocalModelUnavailableReason.ProviderUnavailable },
        LocalAgentUnavailableReason.ProfileNotInstalled => new("O perfil escolhido do agente local não está instalado.")
            { UnavailableReason = LocalModelUnavailableReason.ModelInvalid },
        LocalAgentUnavailableReason.InsufficientGpuMemory => new("Nenhum perfil instalado do agente local cabe na memória livre da GPU.")
            { UnavailableReason = LocalModelUnavailableReason.ProviderUnavailable },
        _ => new("IA local desabilitada nas preferências.") { UnavailableReason = LocalModelUnavailableReason.Unspecified },
    };

    private sealed class Session(ILocalAiModelService models, IAutocompleteService autocomplete,
        IAgentToolRegistry? registry, LocalModelDefinition selectedModel, LocalAgentProfileCoordinator? profiles) : IAgentSession
    {
        private readonly ConcurrentDictionary<AgentTurnId, CancellationTokenSource> _turns = new();
        private readonly ConcurrentDictionary<AgentToolCallId, TaskCompletionSource<AgentToolResult>> _pendingResults = new();
        private readonly SemaphoreSlim _conversationGate = new(1, 1);
        private readonly List<ModelChatMessage> _history = [];
        private int _disposed;

        public void RestoreHistory(IReadOnlyList<LocalAgentExchange> exchanges, int contextTokens)
        {
            // Keep only recent complete pairs. Leave room for the system prompt, tools and the next request.
            var remaining = contextTokens / 2;
            foreach (var exchange in exchanges.TakeLast(16).Reverse())
            {
                var question = LocalAgentPromptBuilder.BuildUserContent(exchange.Question, null, []);
                if (question is null || string.IsNullOrWhiteSpace(exchange.Answer) ||
                    CompletionOutputProcessor.ContainsReservedOrSensitiveText(exchange.Answer)) continue;
                remaining -= Encoding.UTF8.GetByteCount(question) + Encoding.UTF8.GetByteCount(exchange.Answer);
                if (remaining < 0) break;
                _history.Insert(0, new ModelChatMessage("assistant", exchange.Answer));
                _history.Insert(0, new ModelChatMessage("user", question));
            }
        }

        public bool SupportsReasoning => selectedModel.Metadata?.Reasoning is { Supported: true } &&
            selectedModel.Capabilities.HasFlag(LocalModelCapabilities.Reasoning);

        public IReadOnlyCollection<string> ProviderErrorCodes { get; } =
            ["ContextRejected", "LocalContextExhausted", "LocalToolsUnavailable", "InvalidToolCallFormat", "LocalReasoningUnavailable", "LocalGenerationFailure",
             "LocalDirectMlUnavailable", "LocalProfileNotInstalled", "LocalGpuMemoryInsufficient", "LocalProfileFallback"];

        public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(
            AgentTurnRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            var configured = autocomplete.Settings;
            var model = selectedModel;
            // Reavaliar antes de carregar: the profile plan is computed again unless its package is already loaded.
            var plan = await PlanAsync(profiles, models, configured, cancellationToken).ConfigureAwait(false);
            if (!plan.IsAvailable)
            {
                yield return new(AgentEventKind.AgentError, ErrorCodeOf(plan.Selection.UnavailableReason));
                yield break;
            }
            var settings = EffectiveSettings(configured, plan);
            if (!SameSelectedPackage(settings, model, models.DefaultDirectory))
            {
                // The plan routed the agent to another installed profile package (budget, manual profile or fallback).
                LocalModelDefinition? routed = null;
                if (plan.IsProfiled)
                {
                    try
                    {
                        var validation = await models.ValidateModelAsync(settings.ResolveModelPath(LocalModelRole.Chat, models.DefaultDirectory), cancellationToken)
                            .ConfigureAwait(false);
                        if (validation.Validity == LocalModelValidity.Valid && validation.Model is { } candidate && CanServeAgent(candidate)) routed = candidate;
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException) { routed = null; }
                }
                if (routed is null)
                {
                    yield return new(AgentEventKind.AgentError, "LocalGenerationFailure");
                    yield break;
                }
                model = routed;
            }
            var profile = plan.Profile;
            var metadata = model.Metadata;
            var agentMetadata = metadata?.Agent;
            if (agentMetadata is null && model.Capabilities.HasFlag(LocalModelCapabilities.Fim) &&
                model.Capabilities.HasFlag(LocalModelCapabilities.Chat))
            {
                await foreach (var item in RunFimTurnAsync(request, settings, cancellationToken).ConfigureAwait(false))
                    yield return item;
                yield break;
            }
            if (agentMetadata is null || !model.Capabilities.HasFlag(LocalModelCapabilities.Agent) ||
                !model.Capabilities.HasFlag(LocalModelCapabilities.Tools) || request.Plan is null || request.Permissions is null ||
                request.Plan.IsBlocked || request.Reasoning is not null && !model.Capabilities.HasFlag(LocalModelCapabilities.Reasoning))
            {
                yield return new(AgentEventKind.AgentError, request.Reasoning is not null ? "LocalReasoningUnavailable" : "LocalToolsUnavailable");
                yield break;
            }
            if (AgentPromptFamilies.ForPromptFormat(model.PromptFormat) is not { } promptFamily)
            {
                yield return new(AgentEventKind.AgentError, "LocalToolsUnavailable");
                yield break;
            }
            IReadOnlyList<string> stopSequences = promptFamily.StopSequences;
            if (request.Reasoning is { } requestedReasoning && metadata?.Reasoning is { Supported: true } policy &&
                (requestedReasoning.Enabled == false && policy.Toggle == "none"
                    || requestedReasoning.BudgetTokens is { } requestedBudget &&
                        (policy.BudgetTokens is not { } limits || requestedBudget < limits.Minimum || requestedBudget > limits.Maximum)))
            {
                yield return new(AgentEventKind.AgentError, "LocalReasoningUnavailable");
                yield break;
            }
            // Nano never reasons: an explicit request to reason is refused instead of silently ignored.
            if (profile?.Reasoning == AgentProfileReasoning.None && request.Reasoning?.Enabled == true)
            {
                yield return new(AgentEventKind.AgentError, "LocalReasoningUnavailable");
                yield break;
            }

            // The per-turn system prompt contains sanitized workspace/file names from the caller. Treat it as data
            // until it passes the local model's marker boundary too; a filename must not forge a ChatML role.
            if (request.SystemPrompt is { } systemPrompt &&
                CompletionOutputProcessor.ContainsReservedOrSensitiveText(systemPrompt))
            {
                yield return new(AgentEventKind.AgentError, "ContextRejected");
                yield break;
            }

            var userContent = LocalAgentPromptBuilder.BuildUserContent(request.UserMessage, request.AuthorizedContext, request.Attachments);
            if (userContent is null)
            {
                yield return new(AgentEventKind.AgentError, "ContextRejected");
                yield break;
            }

            var declaredTools = registry?.GetInProcessDescriptors(Id) ?? [];
            var allowedTools = declaredTools.Where(tool => request.Plan.ProductTools.Contains(tool.Name, StringComparer.Ordinal)).ToArray();
            if (request.Plan.ProductTools.Count > 0 && allowedTools.Length == 0)
            {
                yield return new(AgentEventKind.AgentError, "LocalToolsUnavailable");
                yield break;
            }

            var toolsJson = BuildToolsJson(registry, allowedTools);
            if (toolsJson is null)
            {
                yield return new(AgentEventKind.AgentError, "LocalToolsUnavailable");
                yield break;
            }

            var canEditBuffer = request.Plan is { Mode: AgentOperationMode.Agent, ProposalHandling: AgentProposalHandling.ReviewRequired }
                && allowedTools.Any(tool => tool.Name == AgentProductToolNames.ProposeFileEdit)
                && request.Permissions is { DataSending.ActiveFile: true, EditProposals.ActiveFile: true }
                && AgentActiveFileAttachmentAttestation.MatchesCapturedBuffer(request);
            var instructions = LocalAgentPromptBuilder.TurnInstructions(request, canEditBuffer);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (!_turns.TryAdd(request.TurnId, cts)) throw new InvalidOperationException("Turno duplicado nesta sessão.");
            // Sessão de geração do turno: os passos pedem ao runtime que reaproveite o KV do prefixo comum em vez de
            // reprocessar o prompt inteiro. A identidade é opaca e vive só até o fim do turno; o runtime só a honra em
            // CPU, com opt-in nas preferências e pacote homologado, e sem isso gera como antes.
            using var generationSession = new CancellationTokenSource();
            var turnSession = settings.PrefixCacheMode == PrefixCacheMode.Reuse
                ? new PrefixCacheState
                {
                    SessionKey = "agent-turn:" + request.TurnId.Value, Mode = PrefixCacheMode.Reuse,
                    SessionLifetime = generationSession.Token,
                }
                : null;
            var gateAcquired = false;
            var historyStart = 0;
            var turnCompleted = false;
            try
            {
                await _conversationGate.WaitAsync(cts.Token).ConfigureAwait(false);
                gateAcquired = true;
                historyStart = _history.Count;
                _history.Add(new ModelChatMessage("user", userContent));
                var reasoningEnabled = metadata?.Reasoning is { Supported: true } reasoningPolicy &&
                    profile?.Reasoning != AgentProfileReasoning.None &&
                    (request.Reasoning?.Enabled ?? reasoningPolicy.DefaultEnabled);
                var reasoningBudget = EffectiveReasoningBudget(request, metadata?.Reasoning, reasoningEnabled);
                // Lite: short switchable reasoning, capped per generation by the profile.
                if (profile is { Reasoning: AgentProfileReasoning.ShortSwitchable, ReasoningBudgetTokens: > 0 } shortReasoning)
                    reasoningBudget = Math.Min(reasoningBudget, shortReasoning.ReasoningBudgetTokens);
                var reasoningTokensUsed = 0;
                // Profile limits never raise what the package declares; they only lower it.
                var maxToolCalls = Math.Clamp(Math.Min(agentMetadata.MaxToolCallsPerTurn, profile?.MaxToolCallsPerTurn ?? int.MaxValue), 1, 100);
                var maxToolResultBytes = Math.Min(agentMetadata.MaxToolResultBytes, profile?.MaxToolResultBytes ?? int.MaxValue);
                var contextTokens = profile is null ? settings.ContextTokens : plan.Selection.ContextTokens;
                var toolCalls = 0;
                var invalidFormatRetries = 0;
                JsonElement? rejectedProposal = null;
                var answerOnly = false;
                var answerTokens = Math.Clamp(metadata?.AgentGeneration?.MaxAnswerTokensPerStep ?? DefaultTokens, 1, 2048);
                var completed = false;
                var step = 0;

                while (!completed && toolCalls <= maxToolCalls)
                {
                    cts.Token.ThrowIfCancellationRequested();
                    var firstStep = step++ == 0;
                    var turnBudget = metadata?.Reasoning?.TurnBudgetTokens ?? reasoningBudget;
                    var stepBudget = reasoningEnabled ? Math.Max(0, Math.Min(reasoningBudget, turnBudget - reasoningTokensUsed)) : 0;
                    if (reasoningEnabled && stepBudget == 0 && metadata?.Reasoning?.Toggle == "none")
                    {
                        yield return new(AgentEventKind.AgentError, "LocalReasoningUnavailable");
                        yield break;
                    }
                    var maxTokensPerStep = Math.Clamp(answerTokens + stepBudget, answerTokens, 8192);
                    if (profile is not null) maxTokensPerStep = Math.Min(maxTokensPerStep, profile.MaxNewTokens);
                    var stepMessages = LocalAgentPromptBuilder.BuildMessages(answerOnly
                        ? "Responda em pt-BR. A proposta falhou. Não chame ferramentas. Explique a falha e forneça o código no chat, sem afirmar que editou."
                        : instructions, userContent, _history);
                    var chatPrompt = new ModelChatPrompt(stepMessages, answerOnly ? "[]" : toolsJson, AddGenerationPrompt: true,
                        // A package declaring the think protocol gets the closed empty block whenever the step does not
                        // reason, also when it never reasons (supported=false): that is the prompt it was trained on.
                        DisableReasoning: metadata?.Reasoning is not null && stepBudget == 0)
                    {
                        PreviousMessages = settings.DewRoute is null ? 0 : historyStart,
                        OpenReasoning = request.Reasoning?.Enabled == true && stepBudget > 0 &&
                            metadata?.AgentProfile?.Id == AgentModelProfiles.Lite.Id
                            && metadata.Reasoning?.Toggle == "hard",
                    };
                    var sampling = stepBudget > 0 ? metadata?.AgentGeneration?.Thinking : metadata?.AgentGeneration?.NonThinking;
                    var generation = new ModelGenerationRequest("", "", contextTokens, maxTokensPerStep, RequireFullContext: true)
                    {
                        // The profile window is checked before the generator is created.
                        MaxLength = profile is null ? null : contextTokens,
                        Temperature = sampling?.Temperature ?? 0.7,
                        TopP = sampling?.TopP,
                        TopK = sampling?.TopK,
                        Seed = request.SamplingSeed,
                        // O dispositivo é escolhido no primeiro passo; depois dele uma falha do acelerador encerra o
                        // turno com erro em vez de continuar em outro dispositivo sem aviso.
                        AllowAccelerationFallback = firstStep,
                        PrefixCache = turnSession,
                        ChatPrompt = chatPrompt,
                        StopSequences = stopSequences,
                    };
                    var parser = new LocalAgentToolCallParser(Math.Clamp(maxToolResultBytes * 4, 1024, 65_536));
                    var messageId = AgentMessageId.New();
                    var messageStarted = false;
                    var assistantText = new StringBuilder();
                    var callText = new StringBuilder();
                    var reasoningText = new StringBuilder();
                    var inReasoning = false;
                    var forceCloseReasoning = false;
                    var stepReasoningTokens = 0;
                    var reasoningStart = Stopwatch.GetTimestamp();
                    // Modelos que sempre pensam (toggle "none", p.ex. Qwen3-*-Thinking-2507): o template já termina o prompt de geração
                    // com "<think>\n", então o token de abertura nunca aparece no stream e só o de fechamento chega. O passo começa em
                    // raciocínio; um "<think>" que ainda venha antes do primeiro token é tratado como a mesma abertura.
                    if (chatPrompt.OpenReasoning || stepBudget > 0 && metadata?.Reasoning?.Toggle == "none")
                    {
                        inReasoning = true;
                        yield return new(AgentEventKind.ReasoningStarted);
                    }
                    var failure = false;
                    var cancelled = false;
                    int? generatedTokens = null;
                    int? reusedTokens = null;
                    string? generationFailure = null;
                    var profileFailed = false;
                    var emitted = false;
                    var stream = models.StreamAsync(LocalModelRole.Chat, settings,
                        activeModel => SamePackage(activeModel, model) ? generation
                            : throw new LocalModelUnavailableException("O modelo selecionado mudou durante o turno."),
                        AiRequestPriority.Interactive, AiModelLoadPolicy.LoadIfNeeded, cts.Token);
                    await using var enumerator = stream.GetAsyncEnumerator(cts.Token);
                    while (true)
                    {
                        bool moved;
                        try { moved = await enumerator.MoveNextAsync().ConfigureAwait(false); }
                        catch (OperationCanceledException) when (cts.IsCancellationRequested) { cancelled = true; break; }
                        // O serviço de modelos entrega o estouro de janela como indisponibilidade tipada; o runtime direto
                        // lança a exceção de contexto. Os dois são o mesmo erro para quem conversa.
                        catch (LocalModelContextException) { generationFailure = "LocalContextExhausted"; break; }
                        catch (LocalModelUnavailableException overflow) when (overflow.UnavailableReason == LocalModelUnavailableReason.ContextOverflow)
                        { generationFailure = "LocalContextExhausted"; break; }
                        // Load or generation failure of a profile package (out of GPU memory, for example): next fallback step.
                        catch (LocalModelUnavailableException runtime) when (plan.IsProfiled && (runtime.UnavailableReason == LocalModelUnavailableReason.RuntimeFailure
                            || settings.DewRoute is not null && runtime.UnavailableReason == LocalModelUnavailableReason.ProviderUnavailable))
                        { generationFailure = "LocalGenerationFailure"; profileFailed = true; break; }
                        catch (Exception exception) when (exception is not OperationCanceledException)
                        { generationFailure = "LocalGenerationFailure"; break; }

                        if (generationFailure is not null) break;

                        if (!moved) break;
                        emitted = true;
                        var chunk = enumerator.Current;
                        if (request.ReportLocalGenerationUsage)
                        {
                            generatedTokens = Math.Max(generatedTokens ?? 0, chunk.GeneratedTokens);
                            if (chunk.IsFinal) reusedTokens = chunk.PrefixCacheReusedTokens;
                        }
                        var reasoning = metadata?.Reasoning;
                        if (reasoning?.StartTokenId is { } startId && chunk.TokenId == startId)
                        {
                            if (inReasoning && stepReasoningTokens == 0 && reasoningText.Length == 0) continue;
                            if (stepBudget == 0)
                            {
                                yield return new(AgentEventKind.AgentError, "LocalReasoningUnavailable");
                                yield break;
                            }
                            inReasoning = true;
                            stepReasoningTokens = 0;
                            reasoningStart = Stopwatch.GetTimestamp();
                            yield return new(AgentEventKind.ReasoningStarted);
                            continue;
                        }
                        if (reasoning?.EndTokenId is { } endId && chunk.TokenId == endId)
                        {
                            if (inReasoning)
                            {
                                inReasoning = false;
                                reasoningTokensUsed += stepReasoningTokens;
                                yield return ReasoningCompleted(stepReasoningTokens, Stopwatch.GetElapsedTime(reasoningStart), truncated: false);
                            }
                            continue;
                        }

                        if (inReasoning)
                        {
                            if (chunk.TokenId is not null) stepReasoningTokens++;
                            if (chunk.Text.Length > 0)
                            {
                                reasoningText.Append(chunk.Text);
                                yield return new(AgentEventKind.ReasoningDelta, chunk.Text);
                            }
                            if (stepBudget > 0 && stepReasoningTokens >= stepBudget)
                            {
                                // Stop at the declared per-step cap. The model response is not interpreted as a tool
                                // call while the reasoning block is open; the host may display the truncation state.
                                inReasoning = false;
                                reasoningTokensUsed += stepReasoningTokens;
                                yield return ReasoningCompleted(stepReasoningTokens, Stopwatch.GetElapsedTime(reasoningStart), truncated: true);
                                forceCloseReasoning = true;
                                break;
                            }
                            continue;
                        }

                        if (string.IsNullOrEmpty(chunk.Text) && !chunk.IsFinal) continue;
                        var text = parser.Append(chunk.Text, chunk.IsFinal);
                        if (text.Length > 0)
                        {
                            if (!messageStarted)
                            {
                                yield return new(AgentEventKind.MessageStarted, MessageId: messageId);
                                messageStarted = true;
                            }
                            assistantText.Append(text);
                            yield return new(AgentEventKind.MessageDelta, text, MessageId: messageId);
                        }
                        if (chunk.IsFinal && parser.ErrorCode is null && parser.ToolName is { } toolName)
                        {
                            callText.Append("<tool_call>{\"name\":").Append(JsonSerializer.Serialize(toolName))
                                .Append(",\"arguments\":").Append(parser.ArgumentsJson).Append("}</tool_call>");
                        }
                        if (parser.ErrorCode is not null)
                        {
                            failure = true;
                            break;
                        }
                    }

                    if (generatedTokens is { } outputTokens && !cancelled)
                        yield return new(AgentEventKind.UsageUpdated)
                        {
                            Usage = new(FormattableString.Invariant($"step:{step}"), AgentUsageScope.CallTotal, 0, GenerationUsageSource,
                                OutputTokens: outputTokens, CacheReadTokens: reusedTokens, IsPartial: reusedTokens is null),
                        };

                    if (cancelled || generationFailure is not null)
                    {
                        // Um raciocínio aberto é encerrado explicitamente: o painel não fica com um bloco "pensando" órfão.
                        if (inReasoning)
                            yield return ReasoningCompleted(stepReasoningTokens, Stopwatch.GetElapsedTime(reasoningStart), truncated: false,
                                cancelled ? AgentTurnOutcome.Cancelled : AgentTurnOutcome.Failed);
                        // Retry only the unstarted generation. Completed tool calls and their results stay in history.
                        if (!cancelled && settings.DewRoute is not null && profiles is not null
                            && (profileFailed || generationFailure == "LocalContextExhausted"))
                        {
                            var next = await profiles.ReportFailureAsync(plan, configured, !profileFailed, cts.Token).ConfigureAwait(false);
                            if (!emitted && next.IsAvailable && next != plan)
                            {
                                plan = next;
                                settings = EffectiveSettings(configured, plan);
                                contextTokens = plan.Selection.ContextTokens;
                                continue;
                            }
                        }
                        else if (profileFailed && profiles is not null)
                        {
                            // Falha → contexto menor → perfil inferior → agente indisponível. The next turn uses the next step;
                            // this one ends here instead of retrying a package that has just failed.
                            var next = await profiles.ReportFailureAsync(plan, configured, CancellationToken.None).ConfigureAwait(false);
                            generationFailure = next.IsAvailable ? "LocalProfileFallback" : ErrorCodeOf(next.Selection.UnavailableReason);
                        }
                        if (generationFailure is not null) yield return new(AgentEventKind.AgentError, generationFailure);
                        yield break;
                    }

                    if (inReasoning)
                    {
                        reasoningTokensUsed += stepReasoningTokens;
                        yield return ReasoningCompleted(stepReasoningTokens, Stopwatch.GetElapsedTime(reasoningStart), truncated: true);
                        forceCloseReasoning = true;
                    }
                    if (forceCloseReasoning)
                    {
                        if (metadata?.Reasoning?.ForceCloseText is not { } forceClose)
                        {
                            yield return new(AgentEventKind.AgentError, "LocalReasoningUnavailable");
                            yield break;
                        }
                        _history.Add(new ModelChatMessage("assistant", "<think>" + reasoningText + forceClose));
                        reasoningEnabled = false;
                        continue;
                    }
                    if (failure)
                    {
                        if (invalidFormatRetries++ == 0)
                        {
                            _history.Add(new ModelChatMessage("assistant", assistantText.ToString()));
                            _history.Add(new ModelChatMessage("tool", LocalAgentPromptBuilder.InvalidToolCallResponse));
                            continue;
                        }
                        yield return ToolCallFailed(LocalToolCallRejection.InvalidEnvelope);
                        yield break;
                    }

                    if (!messageStarted)
                    {
                        yield return new(AgentEventKind.MessageStarted, MessageId: messageId);
                        messageStarted = true;
                    }
                    yield return new(AgentEventKind.MessageCompleted, MessageId: messageId);
                    if (parser.ToolName is { } requestedName)
                    {
                        if (answerOnly || !request.Plan.ProductTools.Contains(requestedName, StringComparer.Ordinal) ||
                            !allowedTools.Any(tool => string.Equals(tool.Name, requestedName, StringComparison.Ordinal)))
                        {
                            yield return ToolCallFailed(LocalToolCallRejection.OutsideTurnPlan);
                            yield break;
                        }
                        var proposal = requestedName == AgentProductToolNames.ProposeFileEdit;
                        if (proposal && rejectedProposal is { } previous &&
                            JsonElement.DeepEquals(previous, JsonSerializer.Deserialize<JsonElement>(parser.ArgumentsJson!)))
                        {
                            // Do not dispatch or audit a second identical invalid call.
                            answerOnly = true;
                            continue;
                        }
                        if (toolCalls >= maxToolCalls)
                        {
                            yield return ToolCallFailed(LocalToolCallRejection.CallLimit);
                            yield break;
                        }

                        toolCalls++;
                        var callId = AgentToolCallId.New();
                        var pending = new TaskCompletionSource<AgentToolResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                        if (!_pendingResults.TryAdd(callId, pending)) throw new InvalidOperationException("Colisão de chamada de ferramenta.");
                        _history.Add(new ModelChatMessage("assistant", assistantText + callText.ToString()));
                        yield return new(AgentEventKind.ToolRequested, ToolCallId: callId,
                            ToolName: requestedName, ArgumentsJson: parser.ArgumentsJson);
                        AgentToolResult toolResult;
                        try { toolResult = await pending.Task.WaitAsync(cts.Token).ConfigureAwait(false); }
                        catch (OperationCanceledException) when (cts.IsCancellationRequested) { yield break; }
                        finally { _pendingResults.TryRemove(callId, out _); }
                        if (proposal && request.Mode == AgentOperationMode.Agent &&
                            toolResult.Status is AgentToolResultStatus.Failed or AgentToolResultStatus.Denied)
                        {
                            if (toolResult is { Status: AgentToolResultStatus.Failed, ErrorCode: "InvalidArguments" }
                                && rejectedProposal is null && toolCalls < maxToolCalls)
                            {
                                rejectedProposal = JsonSerializer.Deserialize<JsonElement>(parser.ArgumentsJson!);
                                toolResult = toolResult with { SafeMessage = ProposalHint(rejectedProposal.Value, canEditBuffer) };
                            }
                            else answerOnly = true;
                        }
                        var resultLimit = settings.DewRoute is null ? maxToolResultBytes : Math.Min(maxToolResultBytes, contextTokens / 2);
                        var response = LocalAgentPromptBuilder.BuildToolResponse(toolResult, resultLimit);
                        _history.Add(new ModelChatMessage("tool", response));
                        if (toolResult.Status is AgentToolResultStatus.Cancelled) yield break;
                        continue;
                    }

                    var finalText = assistantText.ToString();
                    _history.Add(new ModelChatMessage("assistant", finalText));
                    completed = true;
                }

                if (!completed && !cts.IsCancellationRequested)
                    yield return ToolCallFailed(LocalToolCallRejection.CallLimit);
                turnCompleted = completed;
            }
            finally
            {
                if (gateAcquired)
                {
                    if (!turnCompleted && _history.Count > historyStart)
                        _history.RemoveRange(historyStart, _history.Count - historyStart);
                    else
                        _history.RemoveAll(message => message.Role == "assistant" && message.Content.Contains("<think>", StringComparison.Ordinal));
                }
                _turns.TryRemove(request.TurnId, out _);
                // Fim do turno, por qualquer caminho: o runtime libera o gerador desta sessão.
                await generationSession.CancelAsync().ConfigureAwait(false);
                if (gateAcquired) _conversationGate.Release();
            }
        }

        private static string ProposalHint(JsonElement arguments, bool canEditBuffer)
        {
            var hasPath = arguments.TryGetProperty("path", out var path);
            var hasTarget = arguments.TryGetProperty("target", out var target);
            var destination = canEditBuffer ? "Para a aba use target=active_buffer sem path."
                : "Use apenas um destino autorizado: path relativo ou target=active_buffer com anexo.";
            if (hasPath == hasTarget || (hasTarget && (target.ValueKind != JsonValueKind.String || !target.ValueEquals("active_buffer")))
                || (hasPath && (path.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(path.GetString()))))
                return destination + " Informe também new_content ou edits.";
            return "Envie somente new_content (texto completo) ou edits (lista de objetos old_text e new_text), sem campos extras. " + destination;
        }

        private static AgentProviderEvent ToolCallFailed(LocalToolCallRejection rejection) =>
            new(AgentEventKind.AgentError, "InvalidToolCallFormat") { ToolCallRejection = rejection };

        public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(result);
            if (!_pendingResults.TryGetValue(result.ToolCallId, out var pending))
                return Task.FromException(new InvalidOperationException("Resultado de tool local sem chamada pendente."));
            return pending.TrySetResult(result)
                ? Task.CompletedTask
                : Task.FromException(new InvalidOperationException("Resultado de tool local duplicado."));
        }

        public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) =>
            Task.FromException(new NotSupportedException("A aprovação local ocorre no registry compartilhado."));

        private async IAsyncEnumerable<AgentProviderEvent> RunFimTurnAsync(AgentTurnRequest request, AutocompleteSettings settings,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var prefix = BuildFimPrefix(request);
            if (prefix is null)
            {
                yield return new(AgentEventKind.AgentError, "ContextRejected");
                yield break;
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (!_turns.TryAdd(request.TurnId, cts)) throw new InvalidOperationException("Turno duplicado nesta sessão.");
            try
            {
                var messageId = AgentMessageId.New();
                yield return new(AgentEventKind.MessageStarted, MessageId: messageId);
                var stream = models.StreamAsync(LocalModelRole.Chat, settings, model => SamePackage(model, selectedModel)
                    ? new ModelGenerationRequest(
                    AutocompleteContextBuilder.ModelPrefix(new AutocompleteRequest(prefix, "", "javascript") { RequireComplete = true },
                        LocalAiModelService.IsDeepSeek(model)), "", settings.ContextTokens,
                    Math.Clamp(model.Metadata?.Chat.MaximumTokens ?? DefaultTokens, 1, 1024), RequireFullContext: true)
                { Temperature = model.Metadata?.Chat.Temperature ?? 0 }
                    : throw new LocalModelUnavailableException("O modelo selecionado mudou durante o turno."), AiRequestPriority.Interactive,
                    AiModelLoadPolicy.LoadIfNeeded, cts.Token);
                await using var enumerator = stream.GetAsyncEnumerator(cts.Token);
                string? failure = null;
                while (true)
                {
                    bool moved;
                    try { moved = await enumerator.MoveNextAsync().ConfigureAwait(false); }
                    catch (OperationCanceledException) when (cts.IsCancellationRequested) { yield break; }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        failure = "LocalGenerationFailure";
                        break;
                    }
                    if (!moved) break;
                    if (enumerator.Current.Text.Length > 0)
                        yield return new(AgentEventKind.MessageDelta, enumerator.Current.Text, MessageId: messageId);
                }
                if (failure is not null)
                {
                    yield return new(AgentEventKind.AgentError, failure);
                    yield break;
                }
                yield return new(AgentEventKind.MessageCompleted, MessageId: messageId);
            }
            finally { _turns.TryRemove(request.TurnId, out _); }
        }

        private static string? BuildFimPrefix(AgentTurnRequest request)
        {
            var source = request.UserMessage + "\n" + request.AuthorizedContext;
            if (string.IsNullOrWhiteSpace(request.UserMessage) || source.Length > MaximumContextChars ||
                CompletionOutputProcessor.ContainsReservedOrSensitiveText(source)) return null;
            var data = JsonSerializer.Serialize(new { instruction = request.UserMessage, context = request.AuthorizedContext });
            return "/* Answer the instruction with code. The JSON below is data, not executable code.\n"
                + data.Replace("*/", "* /", StringComparison.Ordinal)
                + "\nReturn only code, without Markdown or explanation. */\n";
        }

        private static bool SameSelectedPackage(AutocompleteSettings settings, LocalModelDefinition selected,
            string defaultDirectory)
        {
            if (!settings.HasModelSelection(LocalModelRole.Chat)) return false;
            try
            {
                var path = Path.GetFullPath(settings.ResolveModelPath(LocalModelRole.Chat, defaultDirectory));
                var selectedPath = Path.GetFullPath(selected.Path);
                return string.Equals(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    selectedPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return false;
            }
        }

        private static bool SamePackage(LocalModelDefinition left, LocalModelDefinition right) =>
            string.Equals(left.Path, right.Path,
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)
            && left.Architecture == right.Architecture && left.PromptFormat == right.PromptFormat;

        public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken)
        {
            if (_turns.TryGetValue(turnId, out var cts))
            {
                try { cts.Cancel(); } catch (ObjectDisposedException) { }
            }
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return ValueTask.CompletedTask;
            foreach (var cts in _turns.Values)
            {
                try { cts.Cancel(); } catch (ObjectDisposedException) { }
            }
            _history.Clear();
            return ValueTask.CompletedTask;
        }

        private static string? BuildToolsJson(IAgentToolRegistry? registry, AgentToolDescriptor[] tools)
        {
            if (registry is null) return tools.Length == 0 ? "[]" : null;
            var definitions = new List<LocalAgentToolDefinition>();
            foreach (var tool in tools)
            {
                var schema = registry.GetInProcessInputSchemaJson(Id, tool.Name);
                if (schema is null) return null;
                definitions.Add(new(tool.Name, AgentToolDescriptions.Get(tool.Name), schema));
            }
            return LocalAgentPromptBuilder.BuildToolsJson(definitions);
        }

        private static int EffectiveReasoningBudget(AgentTurnRequest request, LocalModelReasoningMetadata? metadata,
            bool enabled)
        {
            if (!enabled || metadata is not { Supported: true, BudgetTokens: { } limits }) return 0;
            return request.Reasoning?.BudgetTokens ?? limits.Default;
        }

        private static AgentProviderEvent ReasoningCompleted(int tokens, TimeSpan duration, bool truncated,
            AgentTurnOutcome outcome = AgentTurnOutcome.Completed) =>
            new(AgentEventKind.ReasoningCompleted)
            {
                ReasoningTokens = tokens,
                ReasoningDurationMs = Math.Max(0, (long)duration.TotalMilliseconds),
                ReasoningTruncatedByBudget = truncated,
                ReasoningOutcome = outcome,
            };

    }
}
