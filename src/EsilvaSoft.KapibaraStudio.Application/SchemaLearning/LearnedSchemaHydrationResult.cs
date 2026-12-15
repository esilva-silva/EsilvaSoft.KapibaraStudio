namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

/// <summary>
/// Application-layer read result carrying the same three-way availability the LiteDB-backed repository (L14)
/// already computes internally, without leaking any Infrastructure type across the layer boundary.
/// </summary>
/// <param name="Availability">Outcome of the read.</param>
/// <param name="Snapshot">Hydrated snapshot when <see cref="Availability"/> is <see cref="LearnedSchemaHydrationState.Available"/>.</param>
/// <param name="Detail">Structural reason for the isolation; never carries values, URIs or credentials.</param>
public readonly record struct LearnedSchemaHydrationResult(LearnedSchemaHydrationState Availability, LearnedSchemaSnapshot? Snapshot, string? Detail);
