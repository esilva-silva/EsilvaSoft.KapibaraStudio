# OC-06-003 — Ciclo de operações acompanhadas

[Ficha](../tasks/fase-06/OC-06-003-decompor-acompanhamento-de-operacoes.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

A suíte inicial aprovou três casos em `OperationProgressTests`. Astra acrescentou cinco casos para exercitar a disputa entre conclusões, o progresso tardio, a ordem e as fontes da descrição e as falhas de assinantes. O build unitário teve zero avisos e erros. Na execução anterior à mudança, seis casos passaram e os dois novos cenários de falha reproduziram estes defeitos.

| Cenário | Comportamento observado antes da extração |
| --- | --- |
| Um assinante falha na notificação de início | `Begin` propaga a exceção, mas permanece uma operação ativa cujo escopo o chamador nunca recebeu. |
| Um assinante falha na notificação terminal durante o descarte | O escopo deixa de aparecer no registro. Ainda assim, cancelar o token do pai depois do descarte cancela o token do escopo, comprovando que a ligação não foi liberada. |

[ApplicationOperationService](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationService.cs) · [ApplicationOperationScope](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationScope.cs) · [OperationProgressTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/OperationProgressTests.cs)

## Correção e revisão

O registro serializa a retirada da operação ativa e a atualização do último estado terminal. O escopo continua proprietário do token, da política de cadência e dos dados publicados. Quando `Begin` falha ao notificar, o registro remove a operação e o escopo libera seus recursos. Durante `Dispose`, a liberação acontece em `finally`, inclusive quando o assinante terminal lança uma exceção.

Sol conferiu a ordem de aquisição dos locks, a notificação síncrona fora deles e a liberação única do token. O cancelamento solicitado por um assinante ao receber 100% continua possível. Uma notificação de progresso já autorizada pode chegar depois da notificação terminal. `Changed` não transporta um snapshot, e seus observadores consultam apenas o registro atual, que conserva o estado terminal. A prova de progresso posterior ao descarte cobre uma nova chamada a `Report` depois do descarte.

## Aceite

O build Windows da solução passou com zero avisos e erros. Passaram os oito casos de operações, incluindo as duas regressões, e os 39 unitários adjacentes de atualização, Workspace e composição de operações. Também passaram 16 integrações de arquitetura e localização dinâmica.

A inspeção do PNG Headless escuro em zh-CN a 960×760 confirmou que o erro de validação acima dos controles de permissão acompanha a troca de idioma. A lista de ferramentas e o aviso de consentimento permaneceram em português nessa captura. Os catálogos contêm as traduções correspondentes. A atualização desses campos está registrada para a fase de internacionalização. [OC-09-005](../tasks/fase-09/OC-09-005-traduzir-mensagens-de-operacao.md)

**Rastreabilidade local** oc-06-003-before-unit.trx, oc-06-003-after-unit.trx, oc-06-003-after-integration.trx e oc-06-003-solution-build.log em `tmp/oc06-preparacao`. Os artefatos locais de execução não entram no Git.
