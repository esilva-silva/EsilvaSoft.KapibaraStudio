using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>Chamada completa, pronta para o runtime, ou recusada localmente com código seguro.</summary>
internal sealed record ClaudeToolCallState(
    string NativeId, string Name, string? ArgumentsJson, IReadOnlyDictionary<string, JsonElement> Input, string? LocalError);
