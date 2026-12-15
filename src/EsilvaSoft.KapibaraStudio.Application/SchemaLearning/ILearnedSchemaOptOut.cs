using System.Globalization;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

/// <summary>
/// Decides, purely in memory, whether learned schema may be served for a profile — the general and per-connection
/// opt-out required by schema-learning.md. <see cref="LearnedSchemaCatalogSource"/> checks this before any cache
/// lookup or repository call, so "disabled" means zero I/O, not just an empty result.
/// </summary>
public interface ILearnedSchemaOptOut
{
    bool IsServingAllowed(Guid profileId);

    /// <summary>Profiles currently excluded from being served learned schema; a snapshot, safe to enumerate.</summary>
    IReadOnlyCollection<Guid> ExcludedProfiles { get; }

    /// <summary>Replaces the exclusion list with the one persisted in the session (absent list excludes nobody).</summary>
    void ApplyPreferences(WorkspacePreferences preferences);

    /// <summary>Excludes or restores one connection; <see cref="Guid.Empty"/> is never a valid profile.</summary>
    void SetServingExcluded(Guid profileId, bool excluded);
}
