# ADR-OC-005 — Escopo assíncrono

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-002](../tasks/fase-02/OC-02-002-proteger-isolamento-de-abas.md) · [OC-08-003](../tasks/fase-08/OC-08-003-isolar-execucao-por-aba.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Seleção muda enquanto uma operação aguarda.

## Decisão e alternativa

Congelar contexto e associar token e identidade à solicitação da aba. Buscar seleção ao finalizar permite resultado no destino errado.

## Consequência

Revalidar ao alterar roteamento ou encerramento.

**Referências na revisão inicial** — [WorkspaceTabViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs).
