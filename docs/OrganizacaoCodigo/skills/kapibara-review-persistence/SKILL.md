---
name: kapibara-review-persistence
description: "Revisar persistência LiteDB e recuperação no KapibaraStudio. Use em tarefas de persistencia e recuperacao."
---

# Revisar persistência LiteDB e recuperação

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Parta de cópia sintética versionada e localize o proprietário já registrado no contêiner.
2. Simule leitura ilegível, interrupção de gravação, reabertura e concorrência sem segunda conexão ao arquivo.
3. Verifique opt-outs, JSON opt-in, migração aditiva e aviso de falha. Preserve o último estado recuperável.

**Entrega esperada** — Matriz versão, falha, recuperação e risco de retorno. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Astra · **Revisão** Sol

A dupla padrão cobre propriedade do LiteDB, recuperação e compatibilidade dos dados. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../04-Seguranca/persistencia-e-recuperacao.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [IWorkspaceSessionRepository](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs).
- Tarefas aplicáveis — [OC-02-003](../../tasks/fase-02/OC-02-003-proteger-recuperacao-de-sessao.md), [OC-04-004](../../tasks/fase-04/OC-04-004-separar-contratos-de-sessao.md), [OC-05-007](../../tasks/fase-05/OC-05-007-recompor-parciais-de-persistencia.md), [OC-07-001](../../tasks/fase-07/OC-07-001-isolar-banco-local.md), [OC-07-002](../../tasks/fase-07/OC-07-002-proteger-sessao-persistida.md), [OC-07-006](../../tasks/fase-07/OC-07-006-isolar-retomada-de-importacao.md), [OC-12-004](../../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md).
