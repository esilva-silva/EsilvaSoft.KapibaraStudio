namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


public sealed record LocalModelAgentGeneration(
    int MaxAnswerTokensPerStep, LocalModelAgentSampling Thinking, LocalModelAgentSampling NonThinking);
