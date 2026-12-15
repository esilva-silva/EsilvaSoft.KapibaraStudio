using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

public sealed record KapiModel(string Id, string Name, string Version, string Family, string Tier,
    string Repository, string LegacyRepository, string Generation, bool Flagship, string AccentColor,
    string LightColor, string IconKey, string? Revision = null, string? SourceRevision = null)
{
    public string Tag => "v" + Version;
    public string DisplayName => Title(Version);
    public string Title(string? version) => KapiCatalog.Parse(version) is { } parsed
        ? $"{Name} {parsed.ToString(2)}" : Name;
    public string Source => Repository[..^5];
    public bool Legacy => Tier == "legacy";

    public bool Matches(string value) =>
        MatchesRepository(value, Repository) || MatchesRepository(value, LegacyRepository);

    private static bool MatchesRepository(string value, string repository)
    {
        var key = repository[(repository.IndexOf('/') + 1)..];
        return value.Equals(repository, StringComparison.OrdinalIgnoreCase)
            || value.Equals(repository[..^5], StringComparison.OrdinalIgnoreCase)
            || value.Equals(key[..^5], StringComparison.OrdinalIgnoreCase)
            || value.Equals(key, StringComparison.OrdinalIgnoreCase)
            || value.StartsWith(key + "-", StringComparison.OrdinalIgnoreCase);
    }
}
