namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


/// <summary>GPU peak measured on hardware for one generator window (dedicated plus shared), weights and buffers included.</summary>
public readonly record struct AgentVramPeak(int ContextTokens, long VramBytes);
