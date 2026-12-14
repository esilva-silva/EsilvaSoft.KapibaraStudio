# ADR-OC-009 — Qualidade proporcional ao risco

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-004](../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md) · [OC-11-006](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Tamanho revela candidatos sem medir coesão.

## Decisão e alternativa

Usar limites como disparadores de revisão e reduzir exceções conhecidas. Falha automática apenas por linhas incentivaria fragmentação artificial.

## Consequência

Comparar métricas e defeitos após cada contexto.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) · [AgentArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs).
