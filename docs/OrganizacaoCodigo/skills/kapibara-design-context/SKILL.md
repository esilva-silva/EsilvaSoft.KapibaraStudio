---
name: kapibara-design-context
description: "Delimitar contextos e responsabilidades no KapibaraStudio. Use em tarefas de contextos e responsabilidades."
---

# Delimitar contextos e responsabilidades

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Siga um caso do consumidor à implementação, marcando quem decide e quem executa I/O.
2. Anote os dados que atravessam a fronteira, o dono da transação e o motivo de mudança.
3. Compare com o Core existente. Evite criar assembly para uma dependência privada.

**Entrega esperada** — Mapa de entradas, saídas, consumidores, riscos e destino por tipo. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Astra · **Revisão** Sol

A dupla padrão cobre propriedade do estado, consumidores e dependências entre contextos. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../02-Arquitetura/contextos-e-responsabilidades.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [IAppUpdateStorage](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs).
- Tarefas aplicáveis — [OC-00-004](../../tasks/fase-00/OC-00-004-rastrear-interfaces-publicas.md), [OC-01-001](../../tasks/fase-01/OC-01-001-delimitar-contextos.md), [OC-04-006](../../tasks/fase-04/OC-04-006-delimitar-portas-mongodb.md), [OC-04-008](../../tasks/fase-04/OC-04-008-dividir-contratos-de-inteligencia.md), [OC-06-002](../../tasks/fase-06/OC-06-002-isolar-historico-de-consultas.md), [OC-10-005](../../tasks/fase-10/OC-10-005-separar-autocomplete-deterministico.md).
