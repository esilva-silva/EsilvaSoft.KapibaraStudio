# ADR-OC-001 — Contextos e projetos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-001](../tasks/fase-01/OC-01-001-delimitar-contextos.md) · [OC-04-008](../tasks/fase-04/OC-04-008-dividir-contratos-de-inteligencia.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Application concentra portas de naturezas distintas.

## Decisão e alternativa

Extrair por consumidor compartilhado em src/Abstractions e manter adaptadores em src. Uma biblioteca global reduziria projetos mas acoplaria clientes sem relação.

## Consequência

Reavaliar se um assembly não tiver consumidores independentes.

**Referências na revisão inicial** — [WorkspaceService](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [IAiCompletionProvider](../../../src/EsilvaSoft.KapibaraStudio.Application/IAiCompletionProvider.cs) · [AutocompleteArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs).
