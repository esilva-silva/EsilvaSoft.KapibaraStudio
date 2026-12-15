namespace EsilvaSoft.KapibaraStudio.Application.Agents;

public sealed record AgentFileReadResult(AgentFileReadState State, byte[] Bytes);
