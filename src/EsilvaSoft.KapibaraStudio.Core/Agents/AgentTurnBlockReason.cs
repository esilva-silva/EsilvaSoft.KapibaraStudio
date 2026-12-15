namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Why a turn cannot be sent at all.</summary>
public enum AgentTurnBlockReason
{
    None = 0,

    /// <summary>No persisted consent for sending data to the provider's external destination.</summary>
    ConsentMissing = 1,

    /// <summary>
    /// The permissions are malformed (a null section, an undefined enum value, a newer format version...). Nothing is
    /// sent until they are fixed: a malformed value is never read as "allowed".
    /// </summary>
    InvalidPermissions = 2,
}
