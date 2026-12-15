namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed record LocalAgentRenderRenderedRecord(string Schema, string Id, string Contract, string ModelPrefixSha256,
    string SuffixSha256, string? ModelPrefix, string? Suffix, LocalAgentRenderInputRecord? AgentInput);
