namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>Why the candidate folder was not used as the working directory (the dedicated empty folder is used instead).</summary>
public enum AgentCliReadScopeRejection
{
    None,

    /// <summary>No workspace folder chosen in the Files panel.</summary>
    NotProvided,

    InvalidPath,
    NotFound,
    Unreadable,
    VolumeRoot,
    UserProfile,

    /// <summary>The folder is, contains or is inside a protected area (<see cref="AgentCliProtectedArea"/>).</summary>
    ProtectedArea,

    /// <summary>The provider configuration is invalid: nothing can be previewed and no session can start.</summary>
    ConfigurationInvalid,
}
