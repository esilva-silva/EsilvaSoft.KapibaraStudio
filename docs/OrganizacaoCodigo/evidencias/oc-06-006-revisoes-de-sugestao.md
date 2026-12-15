# OC-06-006 — Revisões de sugestões assíncronas

[Ficha](../tasks/fase-06/OC-06-006-isolar-sugestoes-assincronas.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

Os 18 casos existentes passaram na primeira seleção. Sol acrescentou dois cenários que controlam a ordem de conclusão com relógio manual e tarefas sinalizadas, um para fonte imediata e outro para a fonte atrás do debounce. Os 20 casos passaram antes da extração.

| Instante | Observação |
| --- | --- |
| A começa | O provedor permanece pendente e vai ignorar o cancelamento cooperativo. |
| B começa | O coordenador avança a geração, cancela A e entrega outro token a B. |
| B termina | O resultado recente é aceito enquanto A continua pendente. |
| A termina | A sugestão válida da geração superada é descartada. A liberação só limpa a pendência com a mesma identidade. |

## Extração e revisão

O CTS continua sob `using` da solicitação. Registro e troca de geração permanecem sob o lock. O cancelamento da solicitação anterior acontece fora dele. O método principal passou de 65 para 52 linhas físicas. As auxiliares preservam as esperas, as três rechecagens e as métricas de latência e retorno. A estrutura manteve uma máquina de estados por execução, sem criar uma tarefa ou um objeto intermediário por solicitação. [InlineCompletionCoordinator](../../../src/EsilvaSoft.KapibaraStudio.Application/InlineCompletionCoordinator.cs)

Astra conferiu o descarte idempotente, a recusa de novas solicitações, a ordem das métricas e a validação de texto, foco, aba e destino no controlador Desktop antes de publicar. Um callback de cancelamento que lance `AggregateException` antes da entrada no `try` permanece um caminho preexistente fora da cobertura desta extração.

O build Windows da solução passou com zero avisos e erros. Os mesmos 20 unitários e 21 integrações selecionadas passaram, incluindo as 15 guardas e os seis casos de `AutocompleteUiTests`. A inspeção do PNG Headless escuro a 960 pixels conferiu a sugestão cinza a partir do cursor, com o texto do editor e o alvo da aba preservados.

**Rastreabilidade local** oc-06-006-before-unit.trx, oc-06-006-after-unit.trx, oc-06-006-after-integration.trx e oc-06-006-solution-build.log em `tmp/oc06-preparacao`. Os artefatos locais de execução não entram no Git.
