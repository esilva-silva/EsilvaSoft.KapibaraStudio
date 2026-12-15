namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Whether a learned namespace could be served, was never learned, or is isolated as unreadable.</summary>
public enum LearnedSchemaAvailability
{
    /// <summary>Nothing was ever learned for the namespace; absence is not an error.</summary>
    NotLearned = 0,

    /// <summary>The namespace was read and hydrated.</summary>
    Available,

    /// <summary>The stored document is corrupt or written by a newer format: isolated, preserved, never overwritten.</summary>
    Unavailable
}
