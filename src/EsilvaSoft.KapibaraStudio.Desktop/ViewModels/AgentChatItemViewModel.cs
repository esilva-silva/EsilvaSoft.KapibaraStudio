using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// One row of an agent conversation. Messages, tool summaries, notices and proposal references are persisted by the
/// conversation (ADR-056, redacted, never attachment contents); confirmation cards are runtime-only.
/// </summary>
public abstract class AgentChatItemViewModel : ObservableObject
{
    protected static LocalizationViewModel Text => LocalizationViewModel.Current;

    /// <summary>When the row was created (or the persisted entry's timestamp when restored).</summary>
    public DateTimeOffset Timestamp { get; internal set; } = DateTimeOffset.UtcNow;
}
