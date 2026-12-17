using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


public static class KapiCatalog
{
    public static IReadOnlyList<KapiModel> All { get; } = Load();
    public static KapiModel Mist => ByKey("mist");
    public static KapiModel Stream => ByKey("stream");
    public static KapiModel Dew => ByKey("dew");
    public static KapiModel River => ByKey("river");
    /// <summary>Kapi River B (River-P, Ocean pruned to the Qwen3-1.7B shape): evaluation-only, never chosen automatically.</summary>
    public static KapiModel RiverB => ByKey("river-b");
    public static KapiModel Ocean => ByKey("ocean");
    public static KapiModel Classic => ByKey("ocean-classic");

    // By id, not icon: variants of one family (River and River B) share its icon.
    private static KapiModel ByKey(string key) => All.Single(model => model.Id == "kapi." + key + ".mongo");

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
