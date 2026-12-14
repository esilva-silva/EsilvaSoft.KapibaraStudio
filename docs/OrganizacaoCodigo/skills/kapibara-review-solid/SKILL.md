---
name: kapibara-review-solid
description: "Revisar coesão, acoplamento e dependências no KapibaraStudio. Use em tarefas de clean code e solid."
---

# Revisar coesão, acoplamento e dependências

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Agrupe métodos por recursos mutáveis e motivos reais de mudança.
2. Compare consumidores da interface. Detecte membros inutilizados, dependências ocultas e substituições que enfraquecem pré-condições.
3. Priorize violações com exemplo de falha. Não introduza abstração para uma função pura sem fronteira.

**Entrega esperada** — Achados ordenados por risco com referência, consequência e menor correção. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Astra · **Revisão** Sol

A dupla padrão cobre coesão dos serviços e impacto das mudanças nos consumidores. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../03-Padroes/clean-code-e-solid.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [AgentToolRegistry](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs).
- Tarefas aplicáveis — [OC-01-004](../../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md), [OC-06-007](../../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md), [OC-11-006](../../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md).
