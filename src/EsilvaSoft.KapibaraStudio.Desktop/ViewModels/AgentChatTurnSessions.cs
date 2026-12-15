using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class AgentChatTurnSessions(
    AgentChatViewModel host,
    AgentChatServices services,
    Action<AgentChatConversation, string> reportVolatileProviderSessionId)
{
    internal async Task<AgentSessionId> EnsureSessionAsync(
        IAgentRuntime runtime, AgentChatConversation conversation, string providerId, string? modelId, string? localPackage, string? workingDirectory,
        bool persistProviderSession, bool newCopilotReservation, CancellationToken cancellationToken)
    {
        if (conversation.SessionId is { } existing && conversation.SessionProviderId == providerId &&
            conversation.SessionModelId == modelId && conversation.SessionPackage == localPackage &&
            (!string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal) ||
                conversation.SessionPersistsProviderState == persistProviderSession) &&
            !(workingDirectory is null && conversation.SessionWorkingDirectory is not null))
        {
            return existing;
        }

        var providerLabel = host.Providers.FirstOrDefault(option => option.ProviderId == providerId)?.Presentation.DisplayName ?? providerId;
        await CloseSessionAsync(conversation);
        var created = await runtime.StartSessionAsync(new AgentSessionOptions(providerId, modelId, workingDirectory)
        {
            ResumeProviderSessionId = newCopilotReservation ||
                (!persistProviderSession && string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription,
                    StringComparison.Ordinal)) ? null : conversation.ProviderSessionId,
            ReservedProviderSessionId = persistProviderSession && string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription,
                StringComparison.Ordinal) ? conversation.ProviderSessionId : null,
            ConversationId = conversation.Id,
            LocalHistory = localPackage is null ? [] : conversation.LocalHistory.ToArray(),
            Mode = conversation.Mode,
            PersistProviderSession = persistProviderSession,
            ProviderSessionObserver = update => AgentUiDispatch.Post(() =>
            {
                if (update.ProviderSessionId is { } id)
                {
                    if (!persistProviderSession && string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription,
                        StringComparison.Ordinal))
                        reportVolatileProviderSessionId(conversation, id);
                    else
                        AgentChatViewModel.ReportProviderSessionId(conversation, id);
                }
                if (update.Change == AgentProviderSessionChange.ResumeFallback)
                {
                    conversation.ResumeLost = true;
                    if (!string.Equals(providerId, AgentProviderIds.GitHubCopilotSubscription, StringComparison.Ordinal))
                        conversation.ProviderSessionId = null;
                    conversation.Items.Add(new AgentChatNoticeItem(
                        LocalizationViewModel.Current.Format("agentResumeLostForProvider", providerLabel),
                        isWarning: true));
                }
            }),
        }, cancellationToken);
        conversation.SessionId = created;
        conversation.SessionWorkingDirectory = workingDirectory;
        conversation.HasSessionWorkingDirectory = true;
        host.RefreshReadScope();
        conversation.SessionProviderId = providerId;
        conversation.SessionModelId = modelId;
        conversation.SessionPackage = localPackage;
        conversation.SessionPersistsProviderState = persistProviderSession;
        return created;
    }

    internal void ForgetSession(AgentChatConversation conversation)
    {
        conversation.SessionId = null;
        conversation.SessionProviderId = null;
        conversation.SessionModelId = null;
        conversation.SessionPackage = null;
        conversation.SessionPersistsProviderState = null;
        conversation.SessionWorkingDirectory = null;
        conversation.HasSessionWorkingDirectory = false;
        if (ReferenceEquals(host.ActiveConversation, conversation)) host.RefreshReadScope();
    }

    internal async Task CloseSessionAsync(AgentChatConversation conversation)
    {
        if (conversation.SessionId is not { } sessionId || services.Runtime is not { } runtime)
        {
            ForgetSession(conversation);
            return;
        }

        ForgetSession(conversation);
        try
        {
            await runtime.CloseSessionAsync(sessionId, CancellationToken.None);
        }
        catch (Exception)
        {
            // Closing is best effort; the runtime disposes an adapter that does not confirm shutdown.
        }
    }
}
