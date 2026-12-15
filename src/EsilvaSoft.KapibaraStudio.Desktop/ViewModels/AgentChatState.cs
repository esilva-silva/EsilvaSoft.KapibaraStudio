using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public enum AgentChatState
{
    Unavailable,
    NoProvider,
    ProviderUnavailable,
    NotAuthenticated,
    CredentialExpired,
    VaultUnavailable,
    Ready,
    Connecting,
    Generating,
    WaitingTool,
    WaitingApproval,
    Cancelling,
    Completed,
    Cancelled,
    OutcomeUnknown,
    TimedOut,
    Failed,

    /// <summary>The chips of the message were refused by the attachment resolver: nothing was sent.</summary>
    ContextFailed,

    /// <summary>A CLI-delegated provider has no usable working directory: sending is disabled (no fallback).</summary>
    ReadScopeUnavailable,
}
