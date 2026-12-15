namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record ConfirmationTicket(long Generation, string ToolName, string InputHash, DateTimeOffset ExpiresAt);
