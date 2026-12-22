using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using MongoDB.Bson;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDataset;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetMetadata;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed class ToolFormatDatasetContext(KapiSimDomain domain, AgentModelProfile profile, string prefix = "",
    List<ToolFormatDatasetRecord>? records = null, List<ToolFormatCase>? cases = null)
{
    public KapiSimDomain Domain { get; } = domain;
    public AgentModelProfile Profile { get; } = profile;
    /// <summary>Prefix of every pair of an extra domain ("store-"), so pairs stay unique across domains.</summary>
    public string Prefix { get; } = prefix;
    public IReadOnlyList<string> Announced { get; } = AgentToolCatalogV2.Announced([.. QueryPlan], AgentToolCatalogV2.Implemented.Contains);
    public string SystemPrompt => SystemPromptFor(QueryPlan, Announced);
    public JsonElement Tools => MetadataTools(Announced);
    public List<ToolFormatDatasetRecord> Records { get; } = records ?? [];
    public List<ToolFormatCase> Cases { get; } = cases ?? [];

    /// <summary>The same lists, for the examples of another domain.</summary>
    public ToolFormatDatasetContext For(KapiSimDomain other, string otherPrefix) => new(other, Profile, otherPrefix, Records, Cases);

    public IReadOnlyList<BsonDocument> Documents(string collection) =>
        [.. Domain.Collections.Single(item => item.Name == collection).Documents.Select(document => BsonDocument.Parse(document.GetRawText()))];
}
