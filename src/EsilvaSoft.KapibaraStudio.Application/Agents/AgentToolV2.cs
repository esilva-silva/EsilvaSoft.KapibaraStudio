using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// One tool of the <c>kapibara-tools-v2</c> catalog (docs/MVP/contratos/tools-agentes-v2.md). <paramref name="Sources"/>
/// are the v1 tools whose permissions it reuses: it is offered only when the turn plan already contains at least one of
/// them, so the v2 view never reaches anything the v1 plan does not. <paramref name="Replaces"/> are the v1 tools it
/// takes the place of in the catalog announced to the model.
/// </summary>
internal sealed record AgentToolV2(string Name, string Description, string InputSchemaJson, IReadOnlyList<string> Sources,
    IReadOnlyList<string> Replaces, IReadOnlyList<AgentPermission> Permissions)
{
    /// <summary>
    /// The schema announced to the model: <see cref="InputSchemaJson"/> without the limits that only validation needs
    /// (string and array lengths, closed objects, a zero minimum and maxima of 1,000 or more). Arguments are still
    /// validated against the full schema. It keeps the whole catalog near the 1,200 tokens of the spec.
    /// </summary>
    public string PromptSchemaJson { get; } = Compact(InputSchemaJson);

    private static string Compact(string schemaJson)
    {
        var node = JsonNode.Parse(schemaJson)!;
        Strip(node);
        return node.ToJsonString();

        static void Strip(JsonNode? current)
        {
            switch (current)
            {
                case JsonObject obj:
                    foreach (var key in obj.Select(static pair => pair.Key).ToList())
                    {
                        var value = obj[key];
                        if (key is "minLength" or "maxLength" or "minItems" or "maxItems" or "additionalProperties" ||
                            key == "minimum" && value is JsonValue minimum && minimum.TryGetValue<int>(out var low) && low == 0 ||
                            key == "maximum" && value is JsonValue maximum && maximum.TryGetValue<int>(out var high) && high >= 1000)
                            obj.Remove(key);
                        else Strip(value);
                    }
                    break;
                case JsonArray array:
                    foreach (var item in array) Strip(item);
                    break;
            }
        }
    }
}
