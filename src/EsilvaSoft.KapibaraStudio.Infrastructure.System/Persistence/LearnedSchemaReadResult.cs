using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>
/// Typed read result of one learned namespace. A corrupt or future-format document isolates <em>that</em> namespace
/// instead of throwing at the caller or being silently swallowed; the other namespaces stay readable.
/// </summary>
/// <param name="Availability">Outcome of the read.</param>
/// <param name="Snapshot">Hydrated snapshot when <see cref="Availability"/> is <see cref="LearnedSchemaAvailability.Available"/>.</param>
/// <param name="Detail">Structural reason for the isolation; never carries values, URIs or credentials.</param>
public readonly record struct LearnedSchemaReadResult(LearnedSchemaAvailability Availability, LearnedSchemaSnapshot? Snapshot, string? Detail);
