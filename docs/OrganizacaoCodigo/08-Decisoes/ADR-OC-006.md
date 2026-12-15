# ADR-OC-006 — NUnit como padrão

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-005](../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md) · [OC-12-002](../tasks/fase-12/OC-12-002-executar-regressao-nunit.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Suítes principais já usam NUnit 4.

## Decisão e alternativa

Reaproveitar fixtures e priorizar caracterização negativa antes de mover código. Conversão em massa adicionaria ruído sem cobrir novas falhas.

## Consequência

Reavaliar quando aparecer suíte com outro framework.

**Referências na revisão inicial** — [IAgentProvider](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Agents.Abstractions/IAgentProvider.cs) · [AgentProviderContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentProviderContractTests.cs) · [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs).
