# KS-US10-T02 — Estender o `kapilab agent run`

**Estado de execução:** concluída em 16/11/2026 com provider falso (A8). Em 11/12/2026 o repositório de modelos usou o `kapilab agent run` com sementes no agent-v2 publicado (ver KS-US06-T01); `agent bench` com pesos reais ainda não executado. **Versão-alvo:** v0.11.0.

**User story:** [KS-US10 — Avaliar com modelo real e consolidar as evidências](README.md). **Requisitos relacionados:** MVP-008, MVP-011..013. **Entregas oficiais:** F02-E05.

[Índice IA local](../README.md) · [Critérios da fase oficial](../../../docs/MVP/fases/fase-02-v0.11.0.md) · [Tarefas da fase 02](../../fase-02-v0.11.0/README.md)

## Objetivo e dependências

Dar ao KapiLab o que falta para medir o agente de forma repetível.

**Depende de:** [KS-US02-T03 — Preencher semente e amostragem do pacote](../us-02-robustez-do-laco-do-agente/task-03-semente-e-amostragem.md)

## Referências obrigatórias

- [Regras do repositório](../../../AGENTS.md)
- [Regras comuns e comandos](../../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../../docs/MVP/02-requisitos-e-estado.md)
- [Validação e evidências](../../../docs/MVP/06-validacao-e-evidencias.md)
- [KapiLab](../../../tools/KapiLab/README.md)

## Execução

- [x] Adicionar execução com várias sementes e alternância e orçamento de raciocínio.
- [x] Adicionar o benchmark com tempo até a primeira resposta, tokens de raciocínio, orçamento excedido, rejeições tipadas, taxa de saída e pico de RAM amostrado (A8).
- [x] Manter o relatório versionado e apenas com hashes de conteúdo.
- [x] Cobrir com testes do KapiLab; benchmark exige opt-in local e não roda em CI.
- [x] Atualizar os documentos oficiais afetados quando o comportamento mudar e registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Comandos documentados no README do KapiLab e testados; o repositório de modelos consegue usá-los em KT-US06-T03.

- **Automatizável:** testes de comportamento e de falha da alteração, mais restore, build e testes das regras comuns; usam runtime e `HttpMessageHandler` falsos e não carregam modelo.
- **Real/manual:** cenário com modelo real é manual, `[Explicit]` com `Category("LocalModelIntegration")`, em ambiente identificado; sem modelo configurado, não declarar o cenário executado.
- **Conclusão:** todos os critérios obrigatórios aprovados e vinculados à entrega oficial. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

Execução parcial registrada abaixo; itens não exercitados continuam abertos.

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `d8be8dc` em `master`, com as alterações deste lote ainda não commitadas |
| Data, responsável, ambiente e versões | 13/11/2026 · Claude Code a pedido do usuário · Windows 11 · .NET SDK 10.0.402 · Headless, sem modelo real e sem MongoDB |
| Cenários, comandos, esperado e observado | `kapilab agent run` ganhou `--seeds` (até 10; cada tarefa roda uma vez por semente, enviada ao provider como `SamplingSeed`), `--thinking default|on|off` e `--think-budget`. O relatório, ainda `kapilab-agent-run-report-v1` e só com campos acrescentados, traz por execução a semente, o tempo até a primeira resposta e os blocos de raciocínio cortados, e no resumo média e percentil 95 desse tempo, turnos com chamada inválida, turnos com orçamento estourado e taxa de aprovação por semente. Validação, escolha de raciocínio e resumo são funções puras cobertas por `AgentModelRunOptionsTests`. KapiLab.Tests, fora da solução: 732 aprovados, 7 ignorados e 1 falha (`RealWindowsCtrlCPreservesThePriorSampleAndPublishesAnIncompleteCancelledReport`, que depende de CTRL_C_EVENT de console real e já falhava antes deste lote); os 14 testes de `AgentModelRunOptionsTests` passam. Build da solução com `-p:UsedAvaloniaProducts=`: 0 avisos, 0 erros. `dotnet test` da solução: Infrastructure.Agents.Tests 403/403; UnitTests 3.805 aprovados e 20 ignorados; IntegrationTests 1.143 aprovados, 20 ignorados e 2 falhas: `AttachmentsCountTowardsTheInputLimitAndFailTypedWithoutAnyProcess` (bloqueado por variáveis de ambiente do Claude Code herdadas da sessão) e `PreviousSessionKeepsItsUuidRepresentationAndGetsStandardIdentifierMode("JavaLegacy")`, que falhou uma vez na suíte integral e passou três vezes isolado. É a terceira falha intermitente diferente em rodadas integrais desta sessão; nenhuma se repetiu e nenhuma foi diagnosticada. |
| Resultado por critério | Parcial: opções e resumo aprovados por teste; README do KapiLab atualizado. |
| Evidência oficial e artefatos sanitizados | Testes citados acima, em `tests/` e `tools/KapiLab.Tests`; nenhum artefato novo em `docs` |
| Limitações e bloqueios | Não feito: comando `agent bench` separado, tokens por segundo e pico de RAM; as métricas novas saem do próprio `agent run`, sem descarte de aquecimento. Nenhuma rodada com pacote real usou as opções novas. `invalidToolCallTurns` agrupa envelope inválido, tool fora do plano e limite de chamadas, que o provider reporta com o mesmo código. |


### A8 — 16/11/2026

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `0daf48a` em `master`; subcomando `agent bench`, detalhe tipado no provider e testes sintéticos, sem commit |
| Data, responsável, ambiente e versões | 16/11/2026 · Codex · Windows x64 · .NET SDK 10.0.402 · Node.js 24.16.0 · sem pesos reais ou MongoDB real |
| Cenários, comandos, esperado e observado | `dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests --no-build --no-restore -m:1 --filter FullyQualifiedName~LocalAgentProviderToolLoopTests`: 28 aprovados. `dotnet test tools/KapiLab.Tests -m:1 --filter` em `AgentBenchCommandTests` e `AgentModelRunOptionsTests`: 22 aprovados. Provider falso verificou descarte do aquecimento, média/p95, tokens/taxa, retenção só de hashes e as três rejeições. Restore `--locked-mode -m:1` e build `--no-restore -p:UsedAvaloniaProducts= -m:1` passaram. Primeiras compilações do KapiLab apontaram CA1068 e CA1861; itens corrigidos e reexecutados. `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore -m:4` (filtro `TestCategory!=LocalModelIntegration`): Agents 403/403; Unit 3.812 aprovados e 20 ignorados; Integration 1.152 aprovados e 20 ignorados. `dotnet test tools/KapiLab.Tests -m:1`: 741 aprovados e 7 ignorados. `node scripts/check-docs-reader.cjs`: passou (151 arquivos, 1.474 links). |
| Resultado por critério | Comando, opt-in, relatório v1 e métricas implementados e exercitados com provider falso. |
| Limitações e bloqueios | Nenhum benchmark com pesos foi executado. Pico de RAM é amostrado no processo; a taxa é de ponta a ponta. Medições de aceite e pacote CPU de agente continuam pendentes. |

Não armazenar credenciais, texto de raciocínio ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
