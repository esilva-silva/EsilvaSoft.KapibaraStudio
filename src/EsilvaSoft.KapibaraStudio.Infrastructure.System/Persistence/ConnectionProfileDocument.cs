using LiteDB;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class ConnectionProfileDocument
{
    [BsonId]
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string ConnectionString { get; init; } = string.Empty;

    public string? DefaultDatabase { get; init; }

    public string? Environment { get; init; }

    public string? Color { get; init; }

    public string? Tags { get; init; }

    public bool IsReadOnly { get; init; }

    public bool IsFavorite { get; init; }

    public DateTimeOffset? LastConnectedAt { get; init; }

    public string? Folder { get; init; }

    public string? TargetHost { get; init; }

    /// <summary>
    /// Additive field (DEC-L-GENERATION): absent on documents written before this field existed. Missing
    /// values deserialize as null and are treated as "needs a first assignment" by
    /// <c>LiteDbConnectionProfiles.ResolveSourceGenerationId</c>, never as an error and never as a reason to rewrite the
    /// rest of the document.
    /// </summary>
    public Guid? SourceGenerationId { get; init; }

    /// <summary>Additive per-connection local AI context opt-out; legacy profiles preserve the enabled default.</summary>
    public bool LocalAiContextEnabled { get; init; } = true;

    public Guid? SecretReferenceId { get; init; }
    public int? SecretReferenceVersion { get; init; }
}
