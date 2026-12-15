namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

/// <summary>Whether the observations still describe the profile's current source, or an origin it has since left behind.</summary>
public enum LearnedSchemaOrigin
{
    /// <summary>The observed generation matches the profile's current generation, or neither is known yet.</summary>
    Current,

    /// <summary>The profile's generation advanced since the last observation: the structure describes another origin.</summary>
    Superseded
}
