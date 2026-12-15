namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record AgentModelTask(string Id, string Message, string Database, string Collection,
    string[]? ExpectTools = null, string[]? ForbidTools = null, string[]? ExpectAnswerContains = null,
    int TimeoutSeconds = 180, int? ReasoningBudgetTokens = null, string? ActiveFileText = null, bool AttachActiveFile = true);
