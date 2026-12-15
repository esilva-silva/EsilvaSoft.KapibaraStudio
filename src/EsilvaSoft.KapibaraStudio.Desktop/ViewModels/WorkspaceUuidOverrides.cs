using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>Per-connection byte order overrides shared by session snapshots and immutable operation policies.</summary>
internal sealed class WorkspaceUuidOverrides
{
    private readonly Dictionary<Guid, UuidRepresentation> _overrides = [];

    internal void Restore(WorkspacePreferences preferences)
    {
        foreach (var entry in preferences.ProfileUuidRepresentations) _overrides[entry.Key] = entry.Value;
    }

    internal Dictionary<Guid, UuidRepresentation> Snapshot() => new(_overrides);

    internal UuidDisplayPolicy Capture(UuidRepresentation global, IdentifierRepresentationMode mode) =>
        new(global, _overrides, mode);

    internal UuidRepresentation? Get(Guid? profileId) =>
        profileId is { } id && _overrides.TryGetValue(id, out var value) ? value : null;

    internal bool Update(Guid profileId, UuidRepresentation? value)
    {
        if (value is { } defined && !Enum.IsDefined(defined)) throw new ArgumentOutOfRangeException(nameof(value), "Representação UUID desconhecida.");
        if (Get(profileId) == value) return false;
        if (value is null) _overrides.Remove(profileId);
        else _overrides[profileId] = value.Value;
        return true;
    }
}
