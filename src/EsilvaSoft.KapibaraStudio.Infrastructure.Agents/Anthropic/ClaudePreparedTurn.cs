using Anthropic.Models.Messages;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

internal sealed record ClaudePreparedTurn(string? ApiKey, List<MessageParam> Staged, int StagedChars, string? Error);
