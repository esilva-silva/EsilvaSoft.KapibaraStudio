# ADR-OC-002 — Fronteira do piloto

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-001](../tasks/fase-03/OC-03-001-mapear-contratos.md) · [OC-04-001](../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

A assinatura de download recebe escopo concreto.

## Decisão e alternativa

Começar com os cinco tipos de armazenamento e adiar IAppUpdateService. Mover todas as portas juntas exigiria depender da aplicação concreta.

## Consequência

A OC-04-001 verificou a porta mínima de progresso usada internamente no download. A assinatura pública permanece em Application para preservar a compatibilidade de consumidores e implementações da interface. O chamador continua dono da operação. [Evidência da OC-04-001](../evidencias/oc-04-001-2026-12-14-2f00200.md)

**Referências na revisão inicial** — [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) · [ApplicationOperationScope](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationScope.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs).
