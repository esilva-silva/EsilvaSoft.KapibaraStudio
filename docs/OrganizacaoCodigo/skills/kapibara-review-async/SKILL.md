---
name: kapibara-review-async
description: "Revisar concorrência, cancelamento e descarte no KapibaraStudio. Use em tarefas de assincronismo e cancelamento."
---

# Revisar concorrência, cancelamento e descarte

Use com uma tarefa ou um lote delimitado do EsilvaSoft.KapibaraStudio. Identifique a revisão e o comportamento que deve sobreviver à mudança. Uma revisão por si só não autoriza edição.

1. Anote identidade, destino, texto, opções e proprietário do token antes do primeiro await.
2. Intercale duas solicitações com barreiras, feche a aba, complete a mais antiga por último e observe o destinatário.
3. Verifique exceções e descarte único inclusive no encerramento. Não equipare cancelamento a reversão de escrita.

**Entrega esperada** — Linha temporal de eventos com estados terminais e recursos liberados. Identifique cenários ainda sem comprovação.

## Subagentes

**Responsável** Astra · **Revisão** Sol

A dupla padrão cobre correlação das respostas, corridas e descarte dos recursos. Se houver uma [tarefa OC](../../tasks/README.md#subagentes), use os responsáveis indicados na ficha. Quem conduz entrega as provas e limitações. Quem revisa confronta o resultado com o aceite.

## Referências locais

- [Procedimento específico](../../03-Padroes/assincronismo-e-cancelamento.md) e [invariantes](../../../MVP/03-arquitetura-e-invariantes.md).
- Exemplo na revisão inicial em [WorkspaceTabViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs).
- Tarefas aplicáveis — [OC-02-002](../../tasks/fase-02/OC-02-002-proteger-isolamento-de-abas.md), [OC-06-003](../../tasks/fase-06/OC-06-003-decompor-acompanhamento-de-operacoes.md), [OC-06-006](../../tasks/fase-06/OC-06-006-isolar-sugestoes-assincronas.md), [OC-08-003](../../tasks/fase-08/OC-08-003-isolar-execucao-por-aba.md), [OC-08-005](../../tasks/fase-08/OC-08-005-decompor-painel-do-agente.md), [OC-10-002](../../tasks/fase-10/OC-10-002-isolar-ciclo-de-turno.md), [OC-10-004](../../tasks/fase-10/OC-10-004-proteger-inferencia-local.md), [OC-11-003](../../tasks/fase-11/OC-11-003-verificar-descarte-concorrente.md).
