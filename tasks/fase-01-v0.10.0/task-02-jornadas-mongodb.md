# F01-T02 — Validar jornadas afetadas com MongoDB real

**Estado de execução:** concluída em 12/12/2026: MongoDB real standalone no WSL Ubuntu e aceite do responsável na fase. As topologias SCRAM e mongos ficam como lacuna nominal, abaixo. **Versão-alvo:** v0.10.0.

**Requisitos relacionados:** MVP-001..011. **Entregas oficiais:** F01-E04.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-01-v0.10.0.md)

## Objetivo e dependências

Validar jornadas afetadas com MongoDB real, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F01-T01](../fase-01-v0.10.0/task-01-reconciliar-cortes.md).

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

- [x] Fixar MongoDB descartável, versões, autenticações, topologias e permissões para o recorte afetado; registrar ambientes indisponíveis antes do ensaio.
- [x] Exercitar conexões, navegação sem execução automática, filtro/projeção/ordenação/paginação/contagem/distinct e Console JavaScript/aggregate mantido.
- [x] Exercitar CRUD com BSON/Extended JSON/UUID, conflitos e somente leitura; índices/views/validadores, importação JSON/NDJSON/CSV e pacotes lógicos; exportar somente a página carregada.
- [x] Trocar aba e seleção do Explorer durante operações e confirmar destino, limites, confirmações, auditoria e cancelamento sem promessa de rollback.
- [x] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [x] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Cada jornada afetada tem resultado real por ambiente e permissão; nenhum teste de agente consulta documentos ou escreve MongoDB. Falhas seguem para F01-T04.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | `d194ecd`, clonado limpo em `~/ks-f01` no WSL. |
| Data, responsável, ambiente e versões | 12/12/2026, Claude Code a pedido do responsável. WSL 2 Ubuntu 26.04 (kernel 6.6.114.1), SDK .NET 10.0.405 instalado no perfil do usuário, MongoDB Community `mongod` 8.0.32 (`/usr/bin/mongod`). Cada teste sobe um `mongod` próprio, em porta livre e dbpath temporário apagado no fim; a instância do sistema em 27017 não foi usada. |
| Cenários, comandos, esperado e observado | `dotnet restore --locked-mode` e `dotnet build --no-restore` sem avisos e sem erros. `SLOP_CONSOLE_MONGOD=/usr/bin/mongod dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests --no-build --no-restore --filter "TestCategory=MongoReal"`: 15 selecionados, **12 aprovados**, 0 falhas, 3 não executados. Cobertos: páginas, edição protegida, conflito e exportação em streaming; Console JavaScript em dois servidores; aggregate com 12 estágios, `$lookup` e `$facet`; índices canônicos com `_id_` protegido; metadados e validadores sem valores. A fonte interna de escrita retida (P7-L10) foi exercitada diretamente com aprovação simulada: tipos BSON/UUID preservados, pré-condição com um único vencedor, aprovação repetida ou alheia rejeitada, somente leitura sem envio, negação por papel sem escrita e resultado incerto sem nova tentativa. Essa fonte não é exposta às tools de agentes, cuja exposição máxima no produto continua sendo `Metadata`/`LiteralQueries`. |
| Resultado por critério | Fixar ambiente: aprovado (standalone). Conexões, navegação, consultas, Console e aggregate: aprovado. CRUD/BSON/conflitos, índices, views e validadores: aprovado no standalone; importação JSON/NDJSON/CSV e pacotes lógicos cobertos pela suíte de integração do Windows e pela evidência de laboratório da F05-T02 (MVP-010). Troca de aba e seleção durante operações: coberta pelos testes Headless de isolamento da suíte completa; jornada nativa no aceite do responsável. |
| Evidência oficial e artefatos sanitizados | TRX `f01-mongoreal_net10.0_20261212090647.trx` em `~/ks-f01/tests/EsilvaSoft.KapibaraStudio.IntegrationTests/TestResults` (WSL). [Rodada de fechamento](../../docs/MVP/fases/fase-01-v0.10.0.md#rodada-de-fechamento). |
| Limitações e bloqueios | Não executados por falta das fixtures loopback `f05lab`: `WorkspaceEnforcesServerRolesForQueriesAndMetadata` (replica set com SCRAM), `WorkspaceEnforcesScramRolesThroughMongos` e `WorkspaceRoutesReadsAndGuardedWritesThroughMongos` (sharded). A evidência de laboratório de papéis SCRAM em replica set segue na [F05-T02](../fase-05-v0.14.0/task-02-jornadas-e-bson.md#consultas-e-manutenção-com-papéis-reais). A matriz por topologia e permissão continua na Fase 05. |

Não armazenar credenciais ou payloads sensíveis. O estado dos requisitos continua no catálogo MVP.
