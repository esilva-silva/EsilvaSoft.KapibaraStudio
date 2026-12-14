---
name: kapibara-organize-projects
description: "Organizar projetos e referências .NET no KapibaraStudio. Use em tarefas de regras de dependencia."
---

# Organizar projetos e referências .NET

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Levante referências condicionais, solução, locks por backend e consumidores em tools.
2. Simule a nova aresta no grafo transitivo. Recuse ciclos e bibliotecas nativas em contratos.
3. Atualize apenas projetos afetados, regenere locks necessários e repita restore travado nas variantes disponíveis.

**Entrega esperada** — Grafo antes e depois e justificativa por arquivo de lock. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Astra

A dupla padrão cobre referências diretas, variantes de lock e composição do produto. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../02-Arquitetura/regras-de-dependencia.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [IAutocompleteService](../../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs).
- Tarefas aplicáveis — [OC-01-002](../../tasks/fase-01/OC-01-002-definir-regras-de-referencia.md), [OC-03-003](../../tasks/fase-03/OC-03-003-criar-projeto-abstractions.md), [OC-03-005](../../tasks/fase-03/OC-03-005-atualizar-consumidores.md), [OC-04-009](../../tasks/fase-04/OC-04-009-fechar-contratos-de-localizacao.md), [OC-11-005](../../tasks/fase-11/OC-11-005-validar-dependencias-e-publicacao.md).
