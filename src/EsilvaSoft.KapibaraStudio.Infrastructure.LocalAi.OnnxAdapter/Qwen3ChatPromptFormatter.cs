using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;


internal sealed class Qwen3ChatPromptFormatter(
    OnnxModelTokenizer tokenizer, string template, int? reasoningStartTokenId, int? reasoningEndTokenId,
    string? disabledReasoningSuffix) : IChatPromptFormatter
{
    public int? ReasoningStartTokenId => reasoningStartTokenId;
    public int? ReasoningEndTokenId => reasoningEndTokenId;

    public IReadOnlyList<int> RenderTokens(ModelChatPrompt prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        if (prompt.Messages is null || prompt.Messages.Count is < 1 or > 128) throw new InvalidDataException();
        foreach (var message in prompt.Messages)
        {
            if (message is null || message.Role is not ("system" or "user" or "assistant" or "tool")
                || message.Content is null || message.Content.Length > 262_144
                || message.Role is "user" or "tool" && CompletionOutputProcessor.ContainsReservedOrSensitiveText(message.Content))
                throw new InvalidDataException("Mensagem de chat contém formato ou marcador reservado inválido.");
        }
        var tools = prompt.ToolsJson ?? "[]";
        if (tools.Length > 131_072) throw new InvalidDataException();
        using (var json = JsonDocument.Parse(tools))
            if (json.RootElement.ValueKind != JsonValueKind.Array) throw new InvalidDataException();
        var messages = JsonSerializer.Serialize(prompt.Messages.Select(message => new { role = message.Role, content = message.Content }));
        var rendered = tokenizer.ApplyChatTemplate(template, messages, tools, prompt.AddGenerationPrompt);
        if (prompt.OpenReasoning)
        {
            if (!prompt.AddGenerationPrompt || prompt.DisableReasoning || reasoningStartTokenId is null)
                throw new InvalidDataException();
            rendered += "<think>\n";
        }
        if (prompt.DisableReasoning)
        {
            if (!prompt.AddGenerationPrompt || disabledReasoningSuffix is null) throw new InvalidDataException();
            rendered += disabledReasoningSuffix;
        }
        return tokenizer.Encode(rendered);
    }
}
