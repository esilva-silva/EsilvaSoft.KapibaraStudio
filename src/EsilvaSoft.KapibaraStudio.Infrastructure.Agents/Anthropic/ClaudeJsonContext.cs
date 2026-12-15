using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;


[JsonSerializable(typeof(ToolErrorPayload))]
internal sealed partial class ClaudeJsonContext : JsonSerializerContext;
