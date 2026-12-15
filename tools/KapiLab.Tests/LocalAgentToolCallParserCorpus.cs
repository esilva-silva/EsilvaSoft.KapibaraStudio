namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed record LocalAgentToolCallParserCorpus(
    string Schema, string Contract, string ContractSource, LocalAgentToolCallParserVector[] Vectors);
