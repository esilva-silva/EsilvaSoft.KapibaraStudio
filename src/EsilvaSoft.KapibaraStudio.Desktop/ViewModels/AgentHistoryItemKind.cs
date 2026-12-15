using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>State of a history row: readable conversations open; the others are listed but never opened or overwritten.</summary>
public enum AgentHistoryItemKind
{
    Readable,
    Unreadable,
    UnsupportedVersion,
}
