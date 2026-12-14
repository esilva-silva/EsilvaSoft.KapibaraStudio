---
name: kapibara-refactor-class
description: "Decompor classes extensas preservando comportamento no KapibaraStudio. Use em tarefas de classes e metodos."
---

# Decompor classes extensas preservando comportamento

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Escolha uma mudança observável por vez e proteja sucesso e falha com NUnit.
2. Separe política pura de efeitos e mantenha o dono do estado e da compensação explícito.
3. Delegue pela fachada, execute a mesma caracterização e só retire o caminho anterior quando equivalente.

**Entrega esperada** — Responsabilidade extraída, diferença de métricas e resultado dos cenários. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Astra

A dupla padrão cobre equivalência de comportamento em sucesso, falha e cancelamento. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../03-Padroes/classes-e-metodos.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [AgentToolRegistry](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs).
- Tarefas aplicáveis — [OC-05-009](../../tasks/fase-05/OC-05-009-recompor-parciais-de-agentes.md), [OC-06-001](../../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md), [OC-06-004](../../tasks/fase-06/OC-06-004-isolar-coordenacao-de-profiler.md), [OC-06-008](../../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md), [OC-07-004](../../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md), [OC-07-005](../../tasks/fase-07/OC-07-005-separar-previa-de-importacao.md), [OC-10-003](../../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md).
