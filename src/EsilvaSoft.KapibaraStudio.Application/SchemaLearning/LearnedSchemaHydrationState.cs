namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

/// <summary>Outcome of reading one learned namespace with an explicit availability (L15 catalog consumer).</summary>
public enum LearnedSchemaHydrationState
{
    /// <summary>Nothing was ever learned for the namespace; absence is not an error.</summary>
    NotLearned = 0,

    /// <summary>The namespace was read and hydrated.</summary>
    Available,

    /// <summary>The stored document is corrupt or written by a newer format: isolated, preserved, never overwritten.</summary>
    Unavailable
}
