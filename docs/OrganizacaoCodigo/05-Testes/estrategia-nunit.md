# Consolidar NUnit 4

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-005](../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md) · [OC-12-002](../tasks/fase-12/OC-12-002-executar-regressao-nunit.md)

Reutilizar NUnit 4.6.1 e o adapter central. Conferir descoberta e categorias antes de converter qualquer exceção. Preservar parametrização, setup, teardown, paralelismo, ignorados e casos explícitos. Não transformar apoio, processos falsos ou benchmarks em suítes comuns.

CI Windows e Linux executa apenas UnitTests e Infrastructure.Agents.Tests, inclusive em release. IntegrationTests é manual. Sem modelos reais em CI. Testes reais de Hub ou pesos usam Explicit e Category("LocalModelIntegration"). Rodar a guarda local do [checklist](../CHECKLIST.md).

**Referências na revisão inicial** — [IAgentProvider](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Agents.Abstractions/IAgentProvider.cs) · [AgentProviderContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentProviderContractTests.cs) · [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs).
