using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>Why the composer is replaced by a call to action (nothing can be sent).</summary>
public enum AgentSendBlock
{
    None,

    /// <summary>The persisted permissions are being read.</summary>
    Loading,

    /// <summary>No persisted consent for the external destination (<see cref="AgentTurnBlockReason.ConsentMissing"/>).</summary>
    ConsentMissing,

    /// <summary>Malformed permissions (<see cref="AgentTurnBlockReason.InvalidPermissions"/>).</summary>
    InvalidPermissions,

    /// <summary>The stored permissions are unreadable or from a newer version; they are never replaced silently.</summary>
    PermissionsUnreadable,

    /// <summary>No permissions store composed: consent cannot exist.</summary>
    PermissionsUnavailable,
}
