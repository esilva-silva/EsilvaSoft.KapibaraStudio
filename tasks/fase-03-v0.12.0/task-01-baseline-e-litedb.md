# F03-T01 — Reconciliar baseline e diagnosticar locks LiteDB

**Estado de execução:** concluída em 16/11/2026. **Versão-alvo:** v0.12.0.

**Requisitos relacionados:** MVP-011, MVP-014. **Entregas oficiais:** F03-E01.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-03-v0.12.0.md)

## Objetivo e dependências

Reconciliar baseline e diagnosticar locks LiteDB, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F02-T05](../fase-02-v0.11.0/task-05-avaliacao-real.md).

**Gate da fase:** IA local da fase 02 aceita nos critérios aplicáveis; reutilizar registry, sessões, permissões e adapters.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Tools de agentes](../../docs/MVP/contratos/tools-agentes.md)
- [Criação de arquivos](../../docs/MVP/contratos/arquivos-agentes.md)
- [Distribuição e suporte](../../docs/MVP/07-distribuicao-e-suporte.md)

## Execução

- [x] Preservar o aceite das 11 tools de 07/10/2026, mapear a matriz residual e remover a fixture oficial que executava a tool retirada `get_document`.
- [x] Reproduzir locks WORKSPACE-LOG.DB.tmp/PENDING.JSON.tmp com instrumentação sanitizada de ownership, teardown e concorrência.
- [x] Identificar o processo com handle exclusivo, corrigir as janelas de falha comprovadas e testar crash e recuperação pelo owner DI.
- [x] Registrar diagnóstico com captura em tempo real e provas controladas positivas e negativas.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados.
- [x] Registrar evidências e limitações pelo procedimento oficial.

## Aceite e validação

Cada cenário residual tem destino nesta fase e a intermitência LiteDB tem diagnóstico/resolução demonstrável; aceites históricos não são reabertos sem regressão.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

O início foi autorizado com Linux nativo e agente CPU da Fase 02 pendentes. O aceite funcional das 11 tools e da conexão MongoDB de 07/10/2026 conserva seu alcance histórico. A fixture manual `OfficialModelCallsSyntheticDocumentReadWithOneCallApproval` e seus doubles exclusivos foram removidos por dependerem de `get_document`. O roundtrip atual de capturas humanas já tem cobertura sintética em `CopilotRegistryRoundtripTests`; a prova com CLI oficial para essas capturas segue na F03-T05.

| Área residual | Cobertura identificada | Tarefa que recebe as lacunas |
| --- | --- | --- |
| Conta, descoberta, override e protocolo | `CopilotAccountBoundaryTests`, `CopilotAccountCommandConcurrencyTests`, `CopilotCompatibilityBoundaryTests`, `CopilotOfficialRuntimeManualTests` | [F03-T02](task-02-conta-e-runtime.md) |
| Streaming, término, isolamento e revalidação | `CopilotSessionEventContractTests`, `CopilotSessionIsolationTests`, `CopilotEventReplayTests` | [F03-T03](task-03-conversas-e-streaming.md) |
| Reserva, persistência, recuperação, opt-out e exclusão | `AgentChatCopilotDurableReservationTests`, `CopilotPersistentSessionFsStoreTests`, `CopilotSessionDeletionCancellationTests` | [F03-T04](task-04-sessoes-e-recuperacao.md) |
| Tools, propostas, criação e autorizações | `CopilotRegistryRoundtripTests` cobre as 11 tools distribuídas em cenários com SDK fixado/STDIO sintético e registry do produto. `AgentQuerySnapshotToolTests` cobre a fronteira de resultados e diagnósticos capturados. | [F03-T05](task-05-tools-e-propostas.md) |
| Experiência, uso, distribuição e termos | `AgentCopilotConfirmationLayoutTests`, `AgentChatCopilotModelSelectionUiTests`, [contrato de distribuição](../../docs/MVP/07-distribuicao-e-suporte.md) | [F03-T06](task-06-experiencia-e-distribuicao.md) |

`AgentChatCopilotDurableReservationTests` agora usa a pasta sintética `KapibaraStudio.Tests` e o coletor já existente `LiteDbTeardownDiagnostics`. Com `KAPIBARA_TEST_LITEDB_TEARDOWN_DIAGNOSTICS=1`, a primeira falha de compartilhamento registra código, arquivo sintético e PIDs reportados pelo Windows Restart Manager. O erro original ainda falha o teste. O coletor registra a falha sem alterar o handle nem repetir a exclusão.

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `441d3e3` com as alterações locais da Fase 02 e os ajustes nas fixtures da Fase 03 descritos acima. |
| Data, responsável, ambiente e versões | 16/11/2026, Codex a pedido do usuário, Windows `win-x64`, SDK .NET 10.0.402, Copilot SDK 1.0.14 fixado, LiteDB 5.0.21. |
| Cenários, comandos, esperado e observado | Restore locked e build com `-p:UsedAvaloniaProducts=` passaram. Rodada focal filtrada por `Copilot`, `LiteDbTeardownDiagnostics`, `AppUpdateServiceTests` e `RealModelHubAccessIsConfinedToExplicitLocalModelTests`, com coleta opt-in. Agents 186 aprovados, IntegrationTests 206 aprovados e um ignorado, UnitTests 64 aprovados. A reserva durável e os roundtrips de tools passaram. |
| Resultado por critério | Mapeamento inicial e fixture instrumentada. Restart Manager listou o PID do filho com lock induzido. A falha histórica não ocorreu nesta rodada. O diagnóstico causal e a matriz residual por tool ficam abertos. |
| Evidência oficial e artefatos sanitizados | [Baseline oficial](../../docs/MVP/09-baseline-de-validacao.md); TRX local em `tmp/fase03-tests`. |
| Limitações e bloqueios | Rodada sintética, sem autenticação ou sessão de CLI oficial, MongoDB/Atlas real ou desktop nativo. O teste sintético de lock mede a capacidade de observação do Restart Manager, sem atribuir o lock histórico. |

### Reprodução e correção no Windows

Ambiente `win-x64`, .NET SDK 10.0.402, LiteDB 5.0.21 e checkout `441d3e3` com as alterações locais destas duas fases. Procedimento em diretórios sintéticos do teste. A suíte não carregou pesos, não usou CLI oficial e não se conectou a MongoDB.

| Cenário | Observado e veredito |
| --- | --- |
| `WORKSPACE-LOG.DB.tmp` no teardown, antes da correção do updater | A suíte integral com coleta opt-in reproduziu duas violações de compartilhamento `0x80070020`: `CrashAfterOsWriteResumesMigrationAndCleansUncommittedSaveAfterRestart` e `ScannerFindsLegacyPlaintextAsPositiveControlWithoutReturningIt`. O coletor registrou `FileNoLongerPresent` nas duas ocorrências e não obteve PID. IntegrationTests registrou 1.150 aprovados, 20 ignorados e duas falhas. |
| Nomes e posse no LiteDB fixado | `workspace-log.db` é o WAL. O temporário padrão de ordenação é `workspace-tmp.db`. O código da versão fixada usa nomes diferentes de `WORKSPACE-LOG.DB.tmp`. A diferença e o desaparecimento rápido deixam a origem do arquivo `.tmp` em aberto. [Código de nomes do LiteDB 5.0.21](https://github.com/litedb-org/LiteDB/blob/v5.0.21/LiteDB/Utils/FileHelper.cs) |
| Crash com o WAL real ainda aberto | `AbruptWorkerTerminationPreservesCheckpointForRecovery` grava pelo repositório registrado em DI no processo filho. O teste verifica que o WAL existe e recusa abertura exclusiva no Windows enquanto o filho está ativo. Encerra o filho abruptamente, espera a saída, reabre com um único novo proprietário DI e confere o checkpoint `Prepared`. Cenário aprovado. |
| `PENDING.JSON.tmp` com handle mantido | `LockedLegacyPendingTemporaryDoesNotBlockStagingANewUpdate` mantém um handle de escrita no temporário legado, sem compartilhamento de escrita/exclusão. O fluxo público `DownloadAsync` falhou na versão anterior em `AppUpdateInstaller.WritePending`, na abertura do nome fixo. O dono do handle nessa reprodução é a própria fixture. A falha histórica permanece sem PID atribuído. |
| Publicação e recuperação do manifesto | `WritePending` usa um temporário exclusivo por tentativa, fecha o stream e publica por rename no mesmo diretório. O teste de staging passou com o temporário legado ainda bloqueado. O teste do destino bloqueado confirmou falha visível, preservação byte a byte do manifesto anterior, limpeza do temporário da tentativa e sucesso após liberação e nova tentativa explícita. |

Build da solução com zero erros/avisos, restore locked e validação focal final com cinco aprovados. Depois da correção, os IntegrationTests da suíte integral registraram 1.153 aprovados, 20 ignorados e uma nova violação `0x80070020` em `CommonAllowlistedOptionsAreProtectedOnSaveMigrationAndConnection`. O coletor novamente registrou `FileNoLongerPresent`. TRX locais em `tmp/fase03-locks`: `pending-before.trx`, `locks-final-focused.trx`, `f03-lock-before_*.trx` e `f03-lock-after_*.trx`.

A correção comprovada naquele momento cobria o nome fixo do updater. A atribuição do processo por captura em tempo real está registrada abaixo. F03-T02 segue sem execução.

### Captura em tempo real e correção do teardown

No mesmo Windows `win-x64`, a observação filtrou os três nomes `workspace-log.db`, `workspace-log.db.tmp` e `workspace-tmp.db` sob `KapibaraStudio.Tests`. `FileSystemWatcher` registrou criação, renomeação e remoção. ETW com TraceEvent 3.1.21 registrou abertura, status, compartilhamento, PID e fechamento. A sessão de kernel foi iniciada pelo usuário com privilégio administrativo. O controle positivo confirmou o PID do processo que abriu o arquivo sintético com restrição de exclusão e o retorno `0xC0000043` na tentativa de exclusão. [Guia do TraceEvent para captura em tempo real](https://github.com/microsoft/perfview/blob/main/documentation/TraceEvent/TraceEventProgrammersGuide.md)

| Horário UTC | Evidência |
| --- | --- |
| 18:19:27.1938507–.1948542 | Em `CleanupClaimBlocksConcurrentAttachAndSecondCleanupAndSurvivesRestart`, o observador registrou remoção de `workspace-log.db`, criação e remoção de `WORKSPACE-LOG.DB.tmp` e, no mesmo diretório, a violação `0x80070020` capturada pelo teste. O temporário ficou visível por cerca de 0,6 ms. A rotina então vigente repetia a exclusão e o teste terminou aprovado. |
| 18:20:39.1864201–.1866874 | Em outra fixture real `credential-recovery-*`, o ETW registrou `avp.exe` (PID 7740) solicitando `CREATE_NEW` no caminho exato `WORKSPACE-LOG.DB.tmp` com `ShareAccess=None`. O mesmo IRP retornou `0x00000000`. `Cleanup` e `Close` no mesmo objeto ocorreram pelo PID 7740. A enumeração dos serviços do Windows identificou esse PID como `AVP21.26`, Kaspersky Service 21.26. |

As duas observações mostram a janela de corrida que produz a falha: após o fechamento do WAL o scanner cria o `.tmp` e pode manter o arquivo sem compartilhamento enquanto o teste exclui a árvore. O ETW atribui a abertura exclusiva do `.tmp` em execução real da suíte. O HRESULT espontâneo foi registrado em outra rodada com o observador de diretório. A prova controlada reproduz o mesmo conflito com um PID conhecido. A evidência distingue esse arquivo do WAL do LiteDB e não atribui retroativamente cada ocorrência histórica a um PID.

A correção está no teardown dos testes. Após uma violação de compartilhamento, somente sob o diretório sintético validado e com a árvore vazia ou contendo apenas `workspace-log.db.tmp`, o coletor espera até 250 ms pelo desaparecimento do resíduo e conclui com exclusão não recursiva do diretório vazio. O primeiro erro continua registrado. Um WAL, outro arquivo, um temporário persistente ou uma pasta que continue em uso mantém a falha. O retry genérico de cinco segundos da fixture de migração foi substituído pelo caminho restrito. A prova positiva sincroniza a liberação do temporário após a primeira violação e confirma a remoção da pasta. As duas provas negativas preservam a falha com WAL ou temporário persistentemente bloqueado.

`live-watch.trx` e `live-kernel.trx` registraram 1.154 aprovados e 20 ignorados em cada rodada. Doze repetições do recorte anterior somaram 360 aprovados. A sessão ETW encerrou com `LOST 0` e registrou quatro criações exclusivas bem-sucedidas de `avp.exe` em três diretórios reais da suíte, excluídos os controles. A validação focal final `verified-final.trx` teve 47 aprovados, incluindo as três provas de cleanup e a reabertura pelo proprietário DI após crash com o WAL real aberto. Os logs locais filtrados `watch-*.jsonl`, `kernel-*.jsonl` e os TRX estão em `tmp/fase03-etw`.

A validação final em layout padrão (`f03-complete_*.trx`), com restore locked, build e filtro `TestCategory!=LocalModelIntegration`, registrou Agents 403 aprovados, IntegrationTests 1.157 aprovados e 20 ignorados, e UnitTests 3.830 aprovados e 20 ignorados, sem falhas. O caso positivo da fixture confirmou a recuperação após a falha induzida. A rodada integral final não registrou ocorrência espontânea adicional. Uma tentativa intermediária apontada para uma saída isolada não conseguiu localizar os scripts das fixtures Copilot e foi refeita no layout padrão.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
