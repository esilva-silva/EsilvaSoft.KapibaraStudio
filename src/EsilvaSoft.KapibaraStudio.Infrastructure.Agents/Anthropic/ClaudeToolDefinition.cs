using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>Tool declarada ao modelo: metadados estáticos do registry, sem dados privados nem handler.</summary>
internal sealed record ClaudeToolDefinition(string Name, string Description, IReadOnlyDictionary<string, JsonElement> InputSchema);
