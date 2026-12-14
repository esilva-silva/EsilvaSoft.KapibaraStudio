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

public static class KapiCatalog
{
    public static IReadOnlyList<KapiModel> All { get; } = Load();
    public static KapiModel Mist => ByKey("mist");
    public static KapiModel Stream => ByKey("stream");
    public static KapiModel Dew => ByKey("dew");
    public static KapiModel River => ByKey("river");
    public static KapiModel Ocean => ByKey("ocean");
    public static KapiModel Classic => ByKey("ocean-classic");

    private static KapiModel ByKey(string key) => All.Single(model => model.IconKey == key);

    private static KapiModel[] Load()
    {
        using var stream = typeof(KapiCatalog).Assembly.GetManifestResourceStream("kapicoder.json")!;
        return JsonSerializer.Deserialize<KapiModel[]>(stream, JsonSerializerOptions.Web)!;
    }

    public static KapiModel? Find(string value) => All.FirstOrDefault(m => m.Id == value || m.Matches(value));

    public static Version? Parse(string? value) =>
        Version.TryParse(value?.TrimStart('v').Split('-', 2)[0], out var parsed)
        && parsed.Build >= 0 && parsed.Revision == -1 ? parsed : null;

    public static bool IsUpdate(string? installed, string available) =>
        Parse(installed) is { } current && Parse(available) is { } next
        && (next > current || installed!.Contains("-preview", StringComparison.Ordinal));

    public static KapiModel? Installed(string folder, LocalModelMetadata? metadata)
    {
        if (metadata?.ModelId is { } id && Find(id) is { } known) return known;
        if (Find(folder) is { } match) return match;
        if (metadata?.Name is not { } name) return null;
        if (name.StartsWith("KapiCoder-Mongo-Agent agent-v2 ", StringComparison.OrdinalIgnoreCase)) return Classic;
        if (name.Contains("(agent-nano-v2)", StringComparison.OrdinalIgnoreCase)) return Dew;
        if (name.StartsWith("KapiCoder-Mongo-Nano ", StringComparison.OrdinalIgnoreCase)) return Mist;
        if (name.StartsWith("KapiCoder-Mongo-Small ", StringComparison.OrdinalIgnoreCase)) return Stream;
        return All.FirstOrDefault(model => name.StartsWith(model.LegacyRepository[7..^5] + " ONNX", StringComparison.OrdinalIgnoreCase)
            || name.Contains("(" + model.Generation + ")", StringComparison.OrdinalIgnoreCase) && model.Family == "agent");
    }
}
