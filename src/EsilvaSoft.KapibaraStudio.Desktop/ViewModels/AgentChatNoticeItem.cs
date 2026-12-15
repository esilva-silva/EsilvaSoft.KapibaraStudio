using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed class AgentChatNoticeItem(string content, bool isError = false, bool isWarning = false, string? persistenceKey = null) : AgentChatItemViewModel
{
    public const string ReasoningNotSavedKey = "reasoning-not-saved";

    private readonly string _content = content;

    public string Content => PersistenceKey == ReasoningNotSavedKey ? Text.Resolve("agentReasoningNotSaved") : _content;

    /// <summary>Stable discriminator for localized notices that must survive language changes.</summary>
    internal string? PersistenceKey { get; } = persistenceKey;

    public string TimeText => Timestamp.UtcDateTime.ToString("HH:mm 'UTC'", System.Globalization.CultureInfo.InvariantCulture);

    public bool IsError { get; } = isError;

    /// <summary>A visible, non-fatal notice (resume lost, tools unavailable…) shown with the warning outline.</summary>
    public bool IsWarning { get; } = isWarning;
}
