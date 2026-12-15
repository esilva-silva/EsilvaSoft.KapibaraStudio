namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

internal sealed record OpenAiTurnInput(
    string UserMessage, string? AuthorizedContext, IReadOnlyList<(string User, string Assistant)> History,
    OpenAiToolCatalog Tools);
