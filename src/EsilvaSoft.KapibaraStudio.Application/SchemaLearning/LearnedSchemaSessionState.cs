namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

/// <summary>Whether this process has already connected successfully to the profile under its current generation.</summary>
public enum LearnedSchemaSessionState
{
    /// <summary>Nobody in this process confirmed the current origin yet (fresh start, offline, still connecting).</summary>
    Unconfirmed,

    /// <summary>This session connected successfully to the profile under the generation being served.</summary>
    Confirmed
}
