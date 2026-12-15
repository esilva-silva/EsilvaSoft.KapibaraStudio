# OC-10-006 — Isolamento de sessões de provider

[Ficha](../tasks/fase-10/OC-10-006-revisar-isolamento-de-providers.md) · [Fase 10](../09-Fases/fase-10.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Linha temporal verificada

| Etapa | Resultado com o runtime em memória |
| --- | --- |
| Duas sessões recebem o mesmo identificador nativo | A e B mantêm suas próprias pendências e clientes. |
| A inicia o envio e aguarda em uma barreira | Duas chamadas de descarte aguardam a mesma conclusão. Os recursos de A ainda estão em uso. |
| A recebe callback capturado e resultado tardio durante o descarte | Os eventos não reabrem o turno. A solicitação mantém o estado de efeito possível, pois o envio foi iniciado. |
| B recebe seu resultado antes da liberação de A | B aceita uma única resposta, recusa a repetição e conclui sem ser cancelada por A. |
| O envio de A é liberado | Cada handle e cliente é descartado uma vez. Nenhum canário do callback aparece no resultado. |

O risco de cruzar sessões é alto porque a identidade nativa pode se repetir. A prova usa dois clientes falsos do mesmo provider. A revisão comparou o código de autenticação e a cobertura adjacente. Copilot exige sessão autenticada do usuário, Claude Code usa a delegação da CLI e Codex mantém a escolha de conta suportada. Os adaptadores de API conservam suas referências próprias ao cofre. A prova não abre processo de provider ou credenciais reais.

O build passou com zero avisos ou erros. Os 85 testes selecionados passaram, incluindo descarte, correlação, fronteiras de conta e isolamento. As proteções existentes atendem aos cenários caracterizados. `MayHaveTakenEffect` sinaliza que o despacho foi tentado com efeito incerto. [Sessão Copilot](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.Agents/Copilot/CopilotSubscriptionAgentSession.cs) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests/Copilot/CopilotToolResultCorrelationTests.cs)

**Rastreabilidade local** `tmp/oc10-validation/oc-10-006-before-build.log` e `oc-10-006-before.trx` na mesma pasta.
