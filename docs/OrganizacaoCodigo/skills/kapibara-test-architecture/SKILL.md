---
name: kapibara-test-architecture
description: "Validar fronteiras de projetos e de tipos no KapibaraStudio. Use em tarefas de testes de arquitetura."
---

# Validar fronteiras de projetos e de tipos

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Defina aresta proibida por contexto e examine ProjectReference, metadados e assinatura exposta.
2. Crie exemplos positivo e negativo isolados e comprove que o negativo falha pela causa esperada.
3. Inclua assemblies extraídos no alcance de guardas antigas. Respeite a execução manual de IntegrationTests.

**Entrega esperada** — Regra, exceções delimitadas e prova de detecção. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Astra

A dupla padrão cobre alcance das guardas e detecção de referências proibidas. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../05-Testes/testes-de-arquitetura.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [IAgentRuntime](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentRuntime.cs).
- Tarefas aplicáveis — [OC-02-006](../../tasks/fase-02/OC-02-006-criar-guarda-de-dependencias.md), [OC-02-007](../../tasks/fase-02/OC-02-007-criar-guarda-de-tipos-por-arquivo.md), [OC-05-010](../../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md), [OC-10-007](../../tasks/fase-10/OC-10-007-validar-composicao-de-agentes.md), [OC-12-001](../../tasks/fase-12/OC-12-001-reconciliar-grafo-final.md).
