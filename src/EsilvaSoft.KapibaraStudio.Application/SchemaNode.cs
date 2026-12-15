using System.Text.Json;
using System.Text.Json.Nodes;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed class SchemaNode
{
    public HashSet<string> Types { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, SchemaNode> Properties { get; } = new(StringComparer.Ordinal);

    public SchemaNode? Items { get; set; }
}
