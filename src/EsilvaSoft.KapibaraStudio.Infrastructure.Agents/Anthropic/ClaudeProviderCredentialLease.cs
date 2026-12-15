namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>Resultado da resolução: chave ou motivo seguro. A chave nunca é registrada nem copiada para eventos.</summary>
internal readonly record struct ClaudeProviderCredentialLease(string? ApiKey, ClaudeAgentUnavailableReason Reason);
