namespace EsilvaSoft.KapibaraStudio.Application.Agents;


public sealed record AgentAccountCommandResult(AgentAccountCommandOutcome Outcome, AgentAccountStatus? Status);
