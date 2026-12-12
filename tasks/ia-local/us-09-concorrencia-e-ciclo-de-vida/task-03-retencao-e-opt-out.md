# KS-US09-T03 — Validar retenção e opt-out

**Estado de execução:** concluída na parte automatizável em 16/11/2026 (A3 e A5); guia e contrato de IA local atualizados no commit `441d3e3`; sem modelo nem MongoDB reais. **Versão-alvo:** v0.11.0.

**User story:** [KS-US09 — Garantir concorrência, liberação e recuperação](README.md). **Requisitos relacionados:** MVP-011, MVP-012, MVP-013. **Entregas oficiais:** F02-E04.

[Índice IA local](../README.md) · [Critérios da fase oficial](../../../docs/MVP/fases/fase-02-v0.11.0.md) · [Tarefas da fase 02](../../fase-02-v0.11.0/README.md)

## Objetivo e dependências

Validar que conversas, raciocínio e rascunhos seguem as preferências de retenção e opt-out.

**Depende de:** [KS-US05-T03 — Adicionar o canário de privacidade do raciocínio](../us-05-tools-permissoes-e-privacidade/task-03-canario-de-privacidade-do-raciocinio.md)

## Referências obrigatórias

- [Regras do repositório](../../../AGENTS.md)
- [Regras comuns e comandos](../../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../../docs/MVP/02-requisitos-e-estado.md)
- [Validação e evidências](../../../docs/MVP/06-validacao-e-evidencias.md)
- [Arquitetura e invariantes](../../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Tools de agentes](../../../docs/MVP/contratos/tools-agentes.md)

## Execução

- [x] Validar opt-out geral e por conexão para rascunhos e opt-in para entrada JSON (A3).
- [x] Validar retenção e expurgo do raciocínio conforme dias configurados.
- [x] Conferir que resultados, diagnósticos e credenciais não entram em sessão, contexto serializado ou log (A5: canário sintético).
- [x] Usar o proprietário LiteDB registrado em DI; migração apenas aditiva e versionada.
- [x] Atualizar os documentos oficiais afetados quando o comportamento mudar e registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Cada preferência tem teste de respeito e de expurgo; nenhuma segunda conexão ao arquivo local.

- **Automatizável:** testes de comportamento e de falha da alteração, mais restore, build e testes das regras comuns; usam runtime e `HttpMessageHandler` falsos e não carregam modelo.
- **Real/manual:** cenário com modelo real é manual, `[Explicit]` com `Category("LocalModelIntegration")`, em ambiente identificado; sem modelo configurado, não declarar o cenário executado.
- **Conclusão:** todos os critérios obrigatórios aprovados e vinculados à entrega oficial. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

Execução parcial registrada abaixo; itens não exercitados continuam abertos.

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `d8be8dc` em `master`, com as alterações deste lote ainda não commitadas |
| Data, responsável, ambiente e versões | 13/11/2026 · Claude Code a pedido do usuário · Windows 11 · .NET SDK 10.0.402 · Headless, sem modelo real e sem MongoDB |
| Cenários, comandos, esperado e observado | Mapeamento: raciocínio ausente por padrão, só com opt-in e com expiração (`AgentReasoningRetentionTests`); no repositório LiteDB, expurgo apenas do expirado, política do proprietário local e desligar a retenção sem apagar o histórico (`ExpirationPrunesOnlyExpiredReasoningUnderTheRegisteredOwner`, `ReasoningPersistenceRequiresTheLocalOwnerOptInPolicy`, `DisablingRetentionPurgesReasoningOnlyAndLeavesConversationHistory`, `AQueuedAutosaveCannotRestoreReasoningAfterTheOwnerPolicyIsDisabled`); segredos redigidos e resultado de tool recusado na gravação (`SecretsAreRedactedBeforeWritingAndTheStoredCopyIsReturned`, `ToolCallsRejectResultTextAttachmentsAndProposalReferencesWithoutChangingStoredConversation`); migração aditiva (`VersionOneConversationReadsAndMigratesAdditivelyOnNextWrite`). O canário de KS-US05 confirma que o raciocínio não chega ao LiteDB sem opt-in. Rodada focal em UnitTests (`LocalAiModelServiceTests`, `LocalAiModelServiceStreamingTests`, `LocalAiOfflinePreemptionTests`, testes do `LocalAgentProvider`, `AgentReasoningRetentionTests`, `AgentChatHistoryOptOutRaceTests`): 87/87. Rodada focal em IntegrationTests (`LiteDbAgentConversationTests`, `LocalAgentComposedRuntimeTests`): 40/40. Estes testes já existiam; neste lote foram apenas reexecutados e mapeados aos itens da tarefa, sem alteração de produto. Build da solução com `-p:UsedAvaloniaProducts=`: 0 avisos, 0 erros. `dotnet test` da solução: Infrastructure.Agents.Tests 403/403; UnitTests 3.805 aprovados e 20 ignorados; IntegrationTests 1.143 aprovados, 20 ignorados e 2 falhas: `AttachmentsCountTowardsTheInputLimitAndFailTypedWithoutAnyProcess` (bloqueado por variáveis de ambiente do Claude Code herdadas da sessão) e `PreviousSessionKeepsItsUuidRepresentationAndGetsStandardIdentifierMode("JavaLegacy")`, que falhou uma vez na suíte integral e passou três vezes isolado. É a terceira falha intermitente diferente em rodadas integrais desta sessão; nenhuma se repetiu e nenhuma foi diagnosticada. |
| Resultado por critério | Parcial: retenção e persistência de conversas aprovadas. |
| Evidência oficial e artefatos sanitizados | Testes citados acima, em `tests/` e `tools/KapiLab.Tests`; nenhum artefato novo em `docs` |
| Limitações e bloqueios | Não reverificados aqui: opt-out geral e por conexão para rascunhos do editor e opt-in de entrada JSON, que pertencem a outras suítes. |


### A3 — 15/11/2026

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `0daf48a` em `master`; mapeamento de testes existentes e correção do opt-in no autocomplete, sem commit |
| Data, responsável, ambiente e versões | 15/11/2026 · Codex · Windows x64 · .NET SDK 10.0.402 · Node.js 24.16.0 · sem pesos reais ou MongoDB real |
| Cenários, comandos, esperado e observado | Rodada focal de `dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests --no-build --no-restore -m:1 --filter` nas classes e casos abaixo: 72 aprovados. Restore `--locked-mode -m:1` e build `--no-restore -p:UsedAvaloniaProducts= -m:1` passaram; `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore -m:4` (filtro `TestCategory!=LocalModelIntegration`): saída 0; Integration 1.148 aprovados e 20 ignorados. `dotnet test tools/KapiLab.Tests -m:1`: 733 aprovados e 7 ignorados. `node scripts/check-docs-reader.cjs`: passou (151 arquivos, 1.474 links). `WorkspaceSessionPersistencePolicyTests.DraftOptOutAndResultProtectionApplyBeforeStorage` cobre o opt-out geral e por conexão; `LegacyDraftRecoveryTests` cobre o opt-in de entrada ao persistir o rascunho; `ConnectionProfileTests.LocalAiContextPermissionDefaultsOnPerConnectionAndCanBeOptedOut` cobre a preferência por conexão. `AiCompletionProviderTests.InputJsonOnlyReachesTheModelWhenOptedInAndTheSourceIsEnabled` cobre a combinação de consentimento e fonte no prompt v2. |
| Resultado por critério | Opt-outs e os dois opt-ins independentes verificados sem pesos. |
| Limitações e bloqueios | O canário de resultado, diagnóstico e credencial pertence a A5. |


### A5 — 15/11/2026

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `0daf48a` em `master`; canário em `LocalAgentComposedRuntimeTests`, sem commit |
| Data, responsável, ambiente e versões | 15/11/2026 · Codex · Windows x64 · .NET SDK 10.0.402 · Node.js 24.16.0 · sem pesos reais ou MongoDB real |
| Cenários, comandos, esperado e observado | `dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests --no-build --no-restore -m:1 --filter FullyQualifiedName~LocalAgentComposedRuntimeTests`: 16 aprovados. Resultado sintético confirmado no passo da tool e exceção do runtime confirmada por código seguro no log. Marcadores e credencial sintética ausentes do snapshot relido do LiteDB, do contexto serializado e do log. Restore `--locked-mode -m:1` e build `--no-restore -p:UsedAvaloniaProducts= -m:1` passaram; `dotnet test EsilvaSoft.KapibaraStudio.slnx --no-build --no-restore -m:4` (filtro `TestCategory!=LocalModelIntegration`): Agents 403/403; Unit 3.811 aprovados e 20 ignorados; Integration 1.148 aprovados e 20 ignorados. `dotnet test tools/KapiLab.Tests -m:1`: 733 aprovados e 7 ignorados. `node scripts/check-docs-reader.cjs`: passou (151 arquivos, 1.474 links). |
| Resultado por critério | Canário aprovado com runtime falso, registry real e um único owner LiteDB. |
| Limitações e bloqueios | O envelope autorizado do mesmo passo contém intencionalmente o resultado da tool; modelo/MongoDB reais e destinos externos não foram usados. |

Não armazenar credenciais, texto de raciocínio ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
