# OC-11-003 — Callback de cancelamento e descarte concorrente

[Ficha](../tasks/fase-11/OC-11-003-verificar-descarte-concorrente.md) · [Assincronismo](../03-Padroes/assincronismo-e-cancelamento.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Base `2f00200` com os lotes anteriores no workspace.

| Ordem | Observação exigida pelo teste |
| --- | --- |
| Cancelamento de A | O callback entra e espera em uma barreira. O token de A está sinalizado. |
| `Complete(Cancelled)` e `Dispose` de A | As duas chamadas terminam dentro do prazo e produzem uma única notificação terminal. O teste aceita qualquer ordem dessas chamadas. B segue ativa, com token íntegro. |
| Progresso, término e descarte de B | B chega a 100%, conclui com sucesso e permanece o último término. O cancelamento do sinal pai após descarte de B não altera seu token. |
| Liberação do callback de A | As tentativas tardias de publicar progresso e completar com erro não alteram snapshots, registro ativo ou notificações. O teste confirma o fim do callback e o contador de três notificações. |

O ensaio usa barreiras e prazos finitos. O descarte repetido é exercitado na saída dos escopos. A liberação de recursos internos é inferida a partir do comportamento público, incluindo o desvínculo do token pai e o término do callback. O encerramento da operação não representa reversão de uma escrita já iniciada. [Fixture direta](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationOperationScopeConcurrencyTests.cs) · [Controle de escopo](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationScope.cs) · [Corrida de chat](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentChatViewModelCancellationRaceTests.cs)

Build Windows sem avisos ou erros e 12 unitários aprovados, incluindo a corrida nova e as fixtures de operação e chat. Sol conferiu as barreiras, a independência do segundo escopo e a contagem de eventos. O comportamento foi preservado sem alteração de produção.

A prova direta também passou na [seleção acumulada Ubuntu](oc-11-001-privacidade-dos-diagnosticos.md#resultado).

**Rastreabilidade local** `tmp/oc11-validation/oc-11-003-unit.trx`.
