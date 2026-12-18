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
    private readonly IAutocompleteDiagnostics? _diagnostics;

    public LocalAgentProvider(ILocalAiModelService models, IAutocompleteService autocomplete, IAgentToolRegistry? tools = null,
        LocalAgentProfileCoordinator? profiles = null, IAutocompleteDiagnostics? diagnostics = null)
    {
        _models = models ?? throw new ArgumentNullException(nameof(models));
        _autocomplete = autocomplete ?? throw new ArgumentNullException(nameof(autocomplete));
        _tools = tools;
        _profiles = profiles;
        _diagnostics = diagnostics;
    }

    public string ProviderId => Id;
    public bool IsLocal => true;

    /// <summary>
    /// Laboratory only (KapiLab evaluations): pins the tool-message contract, TOON permission and byte ceiling that the
    /// session would otherwise take from the package and the profile plan. The product never sets it. A session takes the
    /// value current when it is created, so an evaluation may change it between cases.
    /// </summary>
    internal LocalAgentToolResultOverride? ToolResultOverride { get; set; }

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
        var plan = await LocalAgentModelSelection.PlanAsync(_profiles, _models, settings, cancellationToken).ConfigureAwait(false);
        if (!plan.IsProfiled && !settings.HasModelSelection(LocalModelRole.Chat))
            return new(false, LocalAgentUnavailableReason.NoModelConfigured, LocalAgentCapabilities.None);
        if (!plan.IsAvailable)
            return new(false, UnavailableReasonOf(plan.Selection.UnavailableReason), LocalAgentCapabilities.None) { Plan = plan };

        LocalModelValidation validation;
        try
        {
            validation = await _models.ValidateModelAsync(
                LocalAgentModelSelection.EffectiveSettings(settings, plan).ResolveModelPath(LocalModelRole.Chat, _models.DefaultDirectory), cancellationToken).ConfigureAwait(false);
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

    private static LocalAgentUnavailableReason UnavailableReasonOf(AgentProfileUnavailableReason reason) => reason switch
    {
        AgentProfileUnavailableReason.DirectMlUnavailable => LocalAgentUnavailableReason.DirectMlUnavailable,
        AgentProfileUnavailableReason.NoProfileInstalled or AgentProfileUnavailableReason.OverrideNotInstalled => LocalAgentUnavailableReason.ProfileNotInstalled,
        _ => LocalAgentUnavailableReason.InsufficientGpuMemory,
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
        // Um contrato declarado e desconhecido (de prompt ou de catálogo de tools) significa que o pacote espera outro
        // prompt: não é servido como agente.
        // Ausência do campo mantém pacotes anteriores carregáveis (só o gate estrito do laboratório o exige).
        var family = AgentPromptFamilies.ForPromptFormat(model.PromptFormat);
        contractSupported = (model.Metadata?.AgentContract is not { } contract ||
            family is not null && family.SupportsContract(contract)) && AgentToolContracts.IsSupported(model.Metadata, family);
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
        var session = new LocalAgentSession(_models, _autocomplete, _tools, availability.Model!, _profiles, _diagnostics)
        {
            ToolResultOverride = ToolResultOverride,
        };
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
}
