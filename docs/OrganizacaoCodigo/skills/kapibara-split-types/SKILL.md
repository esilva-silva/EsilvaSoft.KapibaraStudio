---
name: kapibara-split-types
description: "Separar tipos aninhados e eliminar fragmentação manual no KapibaraStudio. Use em tarefas de organizacao arquivos."
---

# Separar tipos aninhados e eliminar fragmentação manual

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Identifique símbolo, aridade, membros privados capturados e pontos de geração de código.
2. Extraia auxiliares internos com entradas explícitas. Particione responsabilidades de parciais sem fundir milhares de linhas.
3. Preserve uma declaração manual exigida por gerador e confira XAML, reflexão e descoberta NUnit.

**Entrega esperada** — Mapa tipo-arquivo e prova sintática sem aumento de API pública. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Sol · **Revisão** Luna

A dupla padrão cobre correspondência entre símbolos, arquivos e geradores. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../03-Padroes/organizacao-arquivos.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [ApplicationLanguages](../../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguages.cs).
- Tarefas aplicáveis — [OC-01-005](../../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md), [OC-05-001](../../tasks/fase-05/OC-05-001-separar-tipos-do-dominio.md), [OC-05-002](../../tasks/fase-05/OC-05-002-desagrupar-tipos-de-aplicacao.md), [OC-05-003](../../tasks/fase-05/OC-05-003-separar-auxiliares-de-infraestrutura.md), [OC-05-004](../../tasks/fase-05/OC-05-004-separar-estados-de-agentes.md), [OC-05-006](../../tasks/fase-05/OC-05-006-separar-doubles-de-testes.md).
