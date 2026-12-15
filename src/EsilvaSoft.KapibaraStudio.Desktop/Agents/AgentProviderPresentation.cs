using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

// Presentation ports of the native agent chat (phase 7, lote 6). Shared contracts were promoted on 24/09/2026:
// provider descriptor/capabilities/status (Core/Agents + IAgentProvider.Describe/GetStatusAsync + AgentProviderCatalog),
// trusted approval details (IAgentApprovalDetailsSource, AgentEvent.ApprovalExpiresAtUtc), sanitized tool destination
// (AgentEvent.ToolDestination) and API-key writes (IAgentApiKeyStore). What remains here is presentation only: a
// synchronous, localized view of the catalog and the tab snapshot.
//
// P7-L06-WIRING (25/09/2026): the composition root (App.axaml.cs) now registers the OpenAI/Claude adapters
// (Infrastructure.Agents) and a production IAgentProviderCatalog (DesktopAgentProviderCatalog, this folder), built
// only from IAgentRuntime/AgentProviderCatalog/capabilities — no branch by provider brand. ViewModels and Views keep
// depending only on these ports; only the composition root references Infrastructure.Agents, OpenAI, Anthropic or
// ModelContextProtocol (AC-04).
//
// P7-L06-HOST (25/09/2026): the main window hosts AgentChatPanel as a collapsible right-hand surface (Ctrl+Shift+A),
// one AgentChatViewModel per workspace tab, created only when the panel is shown. AgentChatServices come from
// AgentChatServicesFactory, invoked lazily on that first explicit opening. The factory may separately receive the
// lightweight availability service for one restored provider's policy-approved account check, without resolving chat
// runtime, tools or conversation repositories. IAgentApiKeyStore uses OS vault slots mapped by the composition root.
//
// P7-L10-WIRE (25/09/2026): IAgentApprovalDetailsSource is the AgentWriteApprovalCoordinator composed by the
// infrastructure (pending registry write proposals only); unknown or decided approvals still yield no details and the
// dialog stays fail-closed. No write tool is exposed yet (no IAgentMongoWriteSource composed).

/// <summary>
/// Capability-oriented view of a registered provider. The chat reacts to these fields; it never branches on a provider
/// brand. <paramref name="UnavailableReason"/> is a safe code or already localized sentence.
/// <paramref name="FamilyName"/> is display data supplied by the composition root (e.g. the model family shared by two
/// modes of the same vendor) used only to label the mode chip; nothing branches on it.
/// </summary>
public sealed record AgentProviderPresentation(
    string ProviderId,
    string DisplayName,
    AgentDataDestinationKind Destination,
    bool IsAvailable,
    IReadOnlyList<string> Models,
    IReadOnlyList<AgentAuthenticationMethod> AuthenticationMethods,
    AgentProviderAuthState AuthState,
    bool SupportsStreaming = true,
    bool SupportsToolCalling = false,
    string? UnavailableReason = null,
    string? FamilyName = null,
    bool SupportsTurnPlan = false,
    bool IsExperimental = false,
    bool SupportsNativeTools = false,
    bool SupportsReasoning = false,
    bool ReasoningDefaultEnabled = false,
    int? ReasoningDefaultBudgetTokens = null,
    int? ReasoningMinimumBudgetTokens = null,
    int? ReasoningMaximumBudgetTokens = null,
    bool ReasoningCanBeDisabled = true)
{
    /// <summary>
    /// Builds the view from promoted contracts. Destination comes from the catalog entry (provider <c>IsLocal</c>), the
    /// capabilities from the status already intersected with the descriptor; nothing is inferred from the brand.
    /// </summary>
    public static AgentProviderPresentation From(
        AgentProviderEntry entry, AgentProviderStatus status, string? localizedUnavailableReason = null, string? familyName = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(status);
        var descriptor = entry.Descriptor;
        return new AgentProviderPresentation(descriptor.ProviderId, descriptor.DisplayName, entry.Destination,
            status.IsAvailable, status.Models, descriptor.AuthenticationMethods, status.AuthState,
            status.Capabilities.Streaming, status.Capabilities.ToolCalling,
            status.IsAvailable ? null : localizedUnavailableReason, familyName,
            // TurnPlan (ADR-056): what the provider declares, narrowed by the live status once it was checked.
            descriptor.Capabilities.TurnPlan && (!status.IsAvailable || status.Capabilities.TurnPlan),
            IsExperimental: false,
            SupportsNativeTools: descriptor.Capabilities.NativeTools && (!status.IsAvailable || status.Capabilities.NativeTools),
            SupportsReasoning: descriptor.Capabilities.Reasoning && (!status.IsAvailable || status.Capabilities.Reasoning),
            ReasoningDefaultEnabled: status.Capabilities.Reasoning && status.ReasoningDefaultEnabled == true,
            ReasoningDefaultBudgetTokens: status.ReasoningDefaultBudgetTokens,
            ReasoningMinimumBudgetTokens: status.ReasoningMinimumBudgetTokens,
            ReasoningMaximumBudgetTokens: status.ReasoningMaximumBudgetTokens,
            ReasoningCanBeDisabled: status.ReasoningCanBeDisabled != false);
    }
}
