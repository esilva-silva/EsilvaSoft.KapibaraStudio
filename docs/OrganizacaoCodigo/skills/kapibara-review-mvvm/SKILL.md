---
name: kapibara-review-mvvm
description: "Revisar Avalonia, comandos e ViewModels no KapibaraStudio. Use em tarefas de testes de interface."
---

# Revisar Avalonia, comandos e ViewModels

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Leia regras locais do Desktop e design system. Separe foco e janela de estado, comando e acesso a dados.
2. Confira bindings tipados, destino de resultados e seleção sem execução no Explorer.
3. Teste Esc no modal, F6 no editor e retorno de foco. Examine PNGs reais e diferencie ensaio nativo.

**Entrega esperada** — Matriz de ações, destinatários, foco e regressões visuais. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Terra · **Revisão** Sol

A dupla padrão cobre navegação por teclado, bindings e evidências visuais. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../05-Testes/testes-de-interface.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [AgentChatViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/AgentChatViewModel.cs).
- Tarefas aplicáveis — [OC-05-005](../../tasks/fase-05/OC-05-005-separar-tipos-de-apresentacao.md), [OC-05-008](../../tasks/fase-05/OC-05-008-recompor-parciais-de-interface.md), [OC-08-001](../../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md), [OC-08-002](../../tasks/fase-08/OC-08-002-isolar-navegacao-do-explorer.md), [OC-08-004](../../tasks/fase-08/OC-08-004-separar-edicao-de-conexoes.md), [OC-08-006](../../tasks/fase-08/OC-08-006-preservar-preferencias-e-atalhos.md), [OC-08-007](../../tasks/fase-08/OC-08-007-validar-layout-responsivo.md), [OC-09-006](../../tasks/fase-09/OC-09-006-atualizar-nomes-acessiveis.md), [OC-12-003](../../tasks/fase-12/OC-12-003-homologar-experiencia-desktop.md).
