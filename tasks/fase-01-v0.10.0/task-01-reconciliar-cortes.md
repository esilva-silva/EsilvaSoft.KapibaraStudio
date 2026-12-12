# F01-T01 — Reconciliar cortes e evidências

**Estado de execução:** concluída em 12/12/2026, com a reconciliação e a matriz registradas abaixo. **Versão-alvo:** v0.10.0.

**Requisitos relacionados:** MVP-001..011. **Entregas oficiais:** F01-E01, F01-E02, F01-E03.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-01-v0.10.0.md)

## Objetivo e dependências

Reconciliar cortes e evidências, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [Task-R 1](../Task-R%201%20-%20Limpeza%20e%20remoção%20de%20código.md) e baseline funcional existente.

**Gate da fase:** Base funcional existente e cortes registrados pela Task-R 1; não repetir a limpeza.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Inventário de cortes](../../docs/Remover/inventario-tecnico.md)
- [Evidências da Task-R 1](../../docs/Remover/TODO.md)

## Execução

- [x] Conferir o inventário REM-001..009, a Task-R 1 e seus lotes L1–L5 contra o checkout; distinguir implementação concluída, evidência histórica e homologação ainda aberta.
- [x] Mapear consumidores compartilhados e preservações já comprovadas; registrar regressão concreta caso encontrada, sem ampliar remoções.
- [x] Preparar a matriz das jornadas afetadas por F01-E04, com ambiente, procedimento, esperado e lacuna nominal.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Os cortes concluídos conservam seu estado e suas evidências; cada lacuna de F01-E04 possui cenário e tarefa responsável, sem tratar as 5.268 aprovações históricas como nova execução.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | Branch `claude/finalize-phase-01-v0-10-0-fb6030`: inspeção em `c8acb89`, repetida após o rebase sobre o `master` local, em `d194ecd` (inclui `392e2c6`, a fixação da opção B do agente). Árvore limpa no início. |
| Data, responsável, ambiente e versões | 12/12/2026, Claude Code a pedido do responsável. Windows 11 x64 build 26300, SDK .NET 10.0.405. |
| Cenários, comandos, esperado e observado | Os caminhos removidos de REM-001 e REM-006 que o [inventário](../../docs/Remover/inventario-tecnico.md) cita continuam ausentes. Os símbolos `MongoshScriptExecution`, `IScriptExecutionService`, `OperationKillRequest`, `CollectionCompactRequest`, `RuntimeServerParameterRequest`, `EnsureCompactSupported` e `LocalMongoshScriptProcessRunner` não aparecem em `src`. Todos os links de fontes e testes preservados do inventário existem. `AiAutocompleteProvider` continua sem registro no Desktop. Os providers Anthropic, ClaudeCode, Codex, CodexAppServer, Copilot e OpenAi seguem em `Infrastructure.Agents`. |
| Resultado por critério | Aprovado. Nenhum corte reapareceu e nenhuma preservação foi perdida. A única regressão encontrada no escopo foi a exibição técnica do ticket do profiler, corrigida na [F01-T04](task-04-corrigir-e-fechar-base.md). |
| Evidência oficial e artefatos sanitizados | [Rodada de fechamento da fase](../../docs/MVP/fases/fase-01-v0.10.0.md#rodada-de-fechamento). |
| Limitações e bloqueios | Inspeção estática e de links: não prova ausência de código parcial das metas REM-002..005 e REM-008..009, que seguem apenas como metas retiradas. |

### Matriz das jornadas de F01-E04

| Jornada afetada | Ambiente | Procedimento | Esperado | Tarefa |
| --- | --- | --- | --- | --- |
| Conexão, páginas, edição protegida e exportação em streaming (MVP-001, 003..005) | MongoDB 8.0.32 standalone descartável no WSL Ubuntu | `MvpPagesProtectedEditingAndStreamingExportUseRealServer` | BSON preservado, conflito detectado, exportação só da página | [F01-T02](task-02-jornadas-mongodb.md) |
| Console JavaScript e aggregate (MVP-006) | Idem, com dois servidores | `RealDriverSupportsConsoleApiAcrossTwoDisposableServers`, `PhaseTwoTwelveStagesJoinArraysAndFacetUseRealServer` | Console e aggregate mantidos sem mongosh | F01-T02 |
| Índices, metadados e validadores (MVP-002, MVP-009) | Idem | `IndexesAreCanonicalIdempotentAndIdIndexIsProtected`, `MetadataSourceListsKindsValidatorsIndexesAndSamplesWithoutValues` | `_id_` protegido, metadados sem valores | F01-T02 |
| Papéis SCRAM e mongos (MVP-001, MVP-009) | Replica set/sharded `f05lab` com SCRAM | Testes `ShardedMongoWorkspaceTests` e `AuthenticatedMongoMetadataTests` | Negação por papel sem escrita | F01-T02 (fixture ausente; evidência de laboratório da F05-T02) |
| Rascunho legado, sessão ilegível, concorrência e profiler (MVP-007, MVP-011) | Headless Windows e Linux | Suítes completas | Texto sem execução, falha visível, LiteDB único | [F01-T03](task-03-recuperacao-e-desktop.md) |
| Jornadas nativas com diálogos, clipboard, teclado e foco | Desktop Windows e Linux gráficos | Roteiro da F01-T03 | Aceite do responsável | F01-T03 |
| Correções e fechamento | Windows e WSL | Rodada final | Regressões cobertas e documentos atualizados | [F01-T04](task-04-corrigir-e-fechar-base.md) |

Não armazenar credenciais ou payloads sensíveis. O estado dos requisitos continua no catálogo MVP.
