# Projetos de verificação

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-005](../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md) · [OC-12-002](../tasks/fase-12/OC-12-002-executar-regressao-nunit.md)

NUnit 4.6.1 e NUnit3TestAdapter 5.0.0 estão centralizados em [Directory.Packages.props](../../../Directory.Packages.props). Os projetos NUnit examinados já usam o framework pretendido. Migrar somente se surgir outra suíte.

| Pasta de tests | Arquivos C# | Função |
| --- | --- | --- |
| Benchmarks | 34 | Opt-in local EnableBenchmarkTests=true |
| FakeClaudeCode | 1 | Processo falso de integração |
| FakeCodexAppServer | 1 | Processo falso de integração |
| Infrastructure.Agents.Tests | 29 | CI Windows/Linux |
| IntegrationTests | 195 | Execução manual |
| TestSupport | 21 | Suporte compartilhado |
| UnitTests | 297 | CI Windows/Linux |

KapiLab.Tests e os experimentos MCP e OpenAI em eng têm projetos próprios fora da solução principal. Não confundir arquivos com testes descobertos ou aprovados. Ver [cobertura](../05-Testes/matriz-de-cobertura.md).

**Referências na revisão inicial** — [IAgentProvider](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Agents.Abstractions/IAgentProvider.cs) · [AgentProviderContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentProviderContractTests.cs) · [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs).
