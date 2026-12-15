namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Typed outcome of an agent persistence operation. Failures are values the UI must show, never swallowed.</summary>
public enum AgentPersistenceStatus
{
    Succeeded = 0,
    NotFound = 1,

    /// <summary>Optimistic concurrency: the stored revision differs from the expected one. Nothing was written.</summary>
    Conflict = 2,

    /// <summary>The stored document cannot be read. It is kept as is and never overwritten by an empty/default value.</summary>
    Unreadable = 3,

    /// <summary>The stored document has a newer format version. It is kept as is (read-only for this version).</summary>
    UnsupportedVersion = 4,

    /// <summary>The store failed (I/O, locked file...). Nothing may be assumed written.</summary>
    Failed = 5,

    /// <summary>The value was refused before writing (limits, invalid fields).</summary>
    Invalid = 6,
}
