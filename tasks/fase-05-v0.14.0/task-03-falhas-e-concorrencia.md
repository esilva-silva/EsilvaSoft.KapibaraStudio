# F05-T03 — Homologar falhas, concorrência e recuperação

**Estado de execução:** provas parciais de laboratório em 16–17/11/2026, com recuperação de sessão e importação interrompida repetidas no candidato f05.15. **Aceite:** em aberto. **Versão-alvo:** v0.14.0.

**Requisitos relacionados:** MVP-001..015. **Entregas oficiais:** F05-E03.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-05-v0.14.0.md)

## Objetivo e dependências

Homologar falhas, concorrência e recuperação, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F05-T01](../fase-05-v0.14.0/task-01-matriz-de-suporte.md), [F05-T02](../fase-05-v0.14.0/task-02-jornadas-e-bson.md).

**Gate da fase:** Entregas funcionais e atualização das fases anteriores verificadas nos critérios aplicáveis.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Distribuição e suporte](../../docs/MVP/07-distribuicao-e-suporte.md)

## Execução

- [ ] Provocar indisponibilidade/permissão insuficiente, cancelamento e resposta tardia em consultas, escrita humana e transferências.
- [ ] Trocar aba, conexão e Explorer durante await; confirmar captura de origem e ausência de redirecionamento.
- [ ] Exercitar duas conversas, restart/crash, sessão ilegível, lock ocupado, falha de gravação/exclusão e retry.
- [ ] Consolidar evidência concorrente LiteDB, opt-outs e isolamento; cancelar não promete rollback e erro não apaga sessão.
- [ ] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [ ] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Falhas têm comportamento e recuperação comprovados, com diagnóstico das intermitências relevantes e sem extrapolar repetição serial verde.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

A jornada completa desta tarefa segue aberta. A prova real de [queda abrupta do primário](task-02-jornadas-e-bson.md#queda-abrupta-do-primário) cobre recuperação da próxima operação com maioria disponível. Os cenários de [interrupção de transferências](task-02-jornadas-e-bson.md#transferência-e-recuperação-após-interrupção) cobrem os limites entre gravação e atualização do recibo, entre exportação e publicação do manifesto e a reabertura do proprietário LiteDB.

Na [recuperação após queda em janela Windows x64](task-02-jornadas-e-bson.md#recuperação-após-queda-na-janela-windows-x64-f0511), os três documentos confirmados no MongoDB permaneceram após a terminação do processo. A janela do f05.11 reaberta recusou reinício com destino ocupado e eliminou o recibo pendente somente após o reinício confirmado em destino vazio.

No f05.12, o teste de concorrência completou a importação enquanto uma leitura anterior ainda continha o recibo. Quando a leitura retornou, o painel preservou o outro recibo pendente e manteve fora da lista o recibo concluído. A repetição da queda em janela Windows x64 confirmou a atualização do painel sem recarga manual. [Prova no f05.12](task-02-jornadas-e-bson.md#recibo-concluído-sai-da-lista-no-windows-x64-f0512)

As janelas X11 com os assemblies Linux x64 e ARM64 do f05.12 repetiram a terminação após o `BulkWrite`, a recusa com o destino ocupado e a retirada imediata do recibo após o reinício bem-sucedido. O MongoDB descartável preservou os mesmos três documentos. [Prova Linux f05.12](task-02-jornadas-e-bson.md#recuperação-da-importação-avulsa-no-linux-f0512)

Na importação de pacote lógico f05.12, o destino ocupado e a alteração da opção de restaurar definições bloquearam o reinício e preservaram o recibo durável. Com os requisitos do recibo atendidos, o reinício restaurou os documentos e as definições e retirou o recibo sem recarga. [Prova do pacote lógico](task-02-jornadas-e-bson.md#recuperação-de-pacote-lógico-com-definições-no-f0512)

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | A registrar |
| Data, responsável, ambiente e versões | A registrar |
| Cenários, comandos, esperado e observado | A registrar |
| Resultado por critério | Pendente |
| Evidência oficial e artefatos sanitizados | A vincular em docs |
| Limitações e bloqueios | A registrar com impacto, recurso faltante e próximo passo |

### Teardown do inventário de credenciais no Windows

Em 16/11/2026, no checkout `1810888` com alterações locais das Fases 02, 04 e 05, o build Debug passou e a suíte sem `LocalModelIntegration` teve 403 aprovados em Agents, 3.830 aprovados e 20 ignorados em UnitTests, e 1.165 aprovados, 20 ignorados e uma falha em IntegrationTests. `InventoryReportsOnlyOpaqueProfileIdsCategoriesAndVaultCountWithoutWriting` encontrou `WORKSPACE-LOG.DB.tmp` em uso no `Dispose` da pasta sintética. O stack confirmou exclusão recursiva direta e o PID desta ocorrência não foi capturado. A atribuição histórica ao scanner e os limites da solução estão na [captura da F03-T01](../fase-03-v0.12.0/task-01-baseline-e-litedb.md#captura-em-tempo-real-e-correção-do-teardown).

A fixture de inventário passou a criar a pasta sob `KapibaraStudio.Tests` e a usar `LiteDbTeardownDiagnostics`. A rodada focal aprovou 12 testes, incluindo os casos de inventário, a remoção de um resíduo liberado após a violação de compartilhamento, a falha esperada com o WAL ou temporário persistentemente aberto e a guarda de testes locais de modelo. A repetição da suíte de integração após essa correção teve 1.166 aprovados, 20 ignorados e zero falhas. A mudança atua na limpeza da fixture. Logs em `tmp/fase05-replica/worktree-tests-loopback.log` e `worktree-integration-after.log`. A repetição integral antecede a correção de edição de views da F05-T02.

### Recorte automatizado de contexto e recuperação

Em 16/11/2026, no checkout `1810888` com alterações locais das Fases 02, 04 e 05, o build Debug/net10.0 no Windows x64 passou em 102 testes unitários focados e 10 de integração, sem falhas ou ignorados. Os unitários usaram doubles nos limites externos e confirmaram que mudar a seleção não redireciona abas, que uma resposta tardia de importação é descartada, que cancelar uma chamada de agente preserva a outra sessão e que falhas de gravação mantêm o rascunho disponível para nova tentativa. Os testes de integração usaram I/O e LiteDB reais. Confirmaram preservação da sessão ilegível, leitura de recibos após reabrir o proprietário e reserva de conversa durável com provider sintético, sem reenvio automático.

Registros locais `tmp/fase05-t01-mongo/workspace-failure-unit.log` e `workspace-failure-integration.log`.

### Consultas concorrentes com MongoDB real

Em 16/11/2026, a sonda `F05LiveQueryConcurrencyProof` usou a árvore isolada Release de `1810888` com os patches das Fases 04 e 05. O processo Windows x64 usou os view models do Explorer e do workspace, `ConsoleRuntime`, driver e histórico LiteDB. O alvo foi MongoDB Community 8.0.34 standalone, sem autenticação, descartável em Podman/WSL e publicado em loopback. As duas abas nasceram de coleções navegadas por perfis e bancos distintos.

| Cenário | Esperado e observado |
| --- | --- |
| Primeira resposta chega por último | O MongoDB confirmou a entrada do primeiro `find` no failpoint. O Explorer mudou para o segundo perfil e a segunda aba foi aberta e executada enquanto a primeira estava ocupada. A segunda terminou antes. Cada resultado permaneceu na própria aba e o histórico registrou o perfil e o banco de cada consulta. A segunda aba continuou ativa. |
| Cancelar a primeira enquanto ambas consultam | O servidor confirmou a entrada dos dois `find` no failpoint. Cancelar a primeira aba, que estava inativa, mostrou o estado cancelado sem resultado nela. A segunda terminou normalmente e manteve o próprio resultado após a primeira encerrar. |
| Erro do servidor e nova tentativa | O `find` atrasado da primeira aba recebeu código de erro 2 injetado pelo MongoDB. Apenas a primeira aba exibiu o erro, sem resultado. Uma nova execução explícita nessa aba trouxe os dados da origem e limpou o erro. A aba ativa e o resultado da segunda consulta foram preservados. |

O failpoint `failCommand` atrasou o `find` selecionado em 4 s. `waitForFailPoint` confirmou a entrada antes de trocar seleção ou acionar o cancelamento. A instrumentação ficou no servidor descartável; o cliente usou os fluxos normais de consulta. Os três casos passaram na repetição. Registros locais `tmp/fase05-t01-mongo/live-query-concurrency-initial.log` e `live-query-concurrency.log`. A prova de cancelamento é do cliente e da apresentação. O término imediato da consulta no servidor, as conversas pelo runtime oficial, a jornada gráfica nativa e a repetição no candidato final seguem abertos. [Failpoint de teste do MongoDB](https://github.com/mongodb/mongo/wiki/The-failCommand-fail-point)

### Cancelamento de escrita após aplicação no servidor

Em 16/11/2026, a sonda `F05LiveWriteCancellationProof` usou a mesma árvore isolada Release de `1810888` com os patches das Fases 04 e 05. Rodou no Windows x64 contra MongoDB Community 8.0.34 standalone sem autenticação, em contêiner descartável Podman/WSL e loopback. O failpoint `waitAfterCommandFinishesExecution` reteve a resposta do `update` apenas no namespace sintético. Uma conexão independente viu a versão `2` enquanto a execução do Studio ainda aguardava a resposta. [Implementação do failpoint no MongoDB 8.0.34](https://github.com/mongodb/mongo/blob/r8.0.34/src/mongo/db/service_entry_point_common.cpp#L1136)

No editor de documentos e no Console com confirmação, cancelar nesse ponto apresentou o estado cancelado e o aviso sobre os efeitos enviados ao servidor. A releitura encontrou a versão `2` nos dois casos. Na repetição, o histórico do Console registrou `Cancelado` no perfil e banco de origem. A auditoria registrou o envio confirmado com conclusão desconhecida. Tentar salvar novamente no editor com a versão anterior retornou conflito de alteração e preservou a versão `2`.

As duas provas passaram nas duas rodadas. A prova cobre cancelamento após aplicação, antes da resposta ao cliente. A execução da janela e do diálogo nativo, outras topologias e o candidato final seguem abertos. Registros locais `tmp/fase05-t01-mongo/live-write-cancellation-initial.log` e `live-write-cancellation.log`.

### Conversas no runtime oficial do Copilot

Em 16/11/2026, no checkout `1810888` com alterações locais das Fases 02, 04 e 05, foram executados seis testes explícitos Debug/net10.0 no Windows x64 com o Copilot SDK `1.0.14` e a CLI oficial `1.0.99-2` via stdio. O cliente de conta e o de sessão reconheceram a autenticação `user` e expuseram o mesmo catálogo com um modelo. O modo diagnóstico `Empty` reportou ausência de autenticação. O `ping` reportou JSON-RPC 3. A criação e remoção de uma sessão vazia passou sem prompt.

Com prompts exclusivamente sintéticos e ferramentas desabilitadas, a sessão volátil emitiu delta, chegou a `idle` e foi removida. A persistente emitiu resposta, gravou três arquivos de sessão, retomou em outro cliente e foi removida pelo fluxo coordenado. O adaptador cancelou um turno após o primeiro delta, reportou efeito potencial e removeu a sessão volátil. As seis provas passaram, sem falhas ou ignorados. Registros locais `tmp/fase05-t01-mongo/copilot-official-account.log` e `copilot-official-sessions.log`.

Na sonda explícita `F05OfficialCopilotIsolationProof`, a árvore isolada Release de `1810888` com os patches das Fases 04 e 05 usou o provider de produção e `AgentRuntime`. O status confirmou `auto` como único ID elegível. Foram iniciadas duas conversas voláteis com pastas sintéticas independentes e sem ferramentas. Ambas emitiram deltas antes do cancelamento. Cancelar a primeira resultou em `OutcomeUnknown`; a segunda chegou a `Completed`. Cada evento manteve o ID da própria sessão e do turno respectivo. Os IDs das sessões oficiais eram distintos, nenhuma ferramenta foi invocada e ambas foram removidas. A sonda passou. Registro local `tmp/fase05-t01-mongo/copilot-official-isolation.log`, sem textos dos turnos nem IDs de conta ou sessão.

A rodada usou a conta já autenticada. As provas manuais de login e logout continuam registradas na [F03-T02](../fase-03-v0.12.0/task-02-conta-e-runtime.md#resultados-por-cenário). Linux nativo, interface gráfica e candidato final permanecem em aberto.

### Turnos Copilot com os assemblies do candidato Windows x64

Em 17/11/2026, no Windows x64 build 26300, o harness Release do candidato `0.14.0-f05.3` executou os testes explícitos abaixo com a conta já autenticada, SDK `1.0.14` e CLI oficial `1.0.99-2`. Os assemblies do Studio e do SDK vieram do ZIP com SHA-256 `753A57D3C276E526EDA4F2D106FEF53DBDE1F43D0B5A12F6C9F61EA798A3C317`. A sessão de cada teste recebeu apenas texto sintético e ferramentas desabilitadas.

| Teste explícito | Esperado e observado |
| --- | --- |
| `OfficialRuntimeCreatesStreamsAndDeletesVolatileSession` | A sessão volátil emitiu delta, chegou a `idle` e foi removida. |
| `OfficialRuntimePersistsResumesAndErasesSessionFsConversationWithoutTools` | A sessão emitiu resposta, gravou três arquivos no SessionFs, retomou em outro cliente e foi removida. |
| `OfficialAdapterCancelsLiveTurnAndReportsPossibleEffect` | O cancelamento após o primeiro delta reportou efeito potencial e removeu a sessão volátil. |

A primeira execução com os três casos descobertos aprovou a sessão persistente. A extração usada para preparar o harness havia omitido `e_sqlite3.dll`, necessária para criar a sessão volátil. A DLL nativa foi recuperada do single-file do ZIP com SHA-256 `B7385D722C83FB52142A00477A726723745916D22A555711EE89834C1111FB2E`. A repetição aprovou os três casos em 37,5 s, com código de saída zero. O ajuste ficou no harness.

Registros locais em `tmp/fase05-candidate-f05.3/`, com `copilot-winx64-synthetic-turns-final.log` para a execução que revelou a dependência, `extract-copilot-native.py` para a extração e `copilot-winx64-synthetic-turns-native.log` para a repetição. O filtro `dotnet vstest` selecionou exatamente os três métodos da tabela.

Na mesma data e com o mesmo ZIP, a sonda `F05OfficialCopilotIsolationProof.CancelOneActiveOfficialConversationWhileTheOtherCompletes` foi recompilada em Release contra os assemblies extraídos. O `AgentRuntime` abriu duas sessões oficiais distintas, ambas com `auto`, pastas sintéticas independentes e ferramentas desabilitadas. A sonda esperou um delta em cada conversa enquanto ambas ainda estavam ativas. Cancelar a primeira produziu `OutcomeUnknown` na sua origem e a segunda chegou a `Completed`. Os eventos preservaram seus IDs de sessão e turno, nenhuma ferramenta foi invocada e as duas sessões voláteis foram removidas. O teste selecionado passou em 41,2 s, com código de saída zero.

Os registros `copilot-isolation-build.log`, `copilot-isolation-hashes.log` e `copilot-isolation-candidate.log` guardam a compilação, os hashes e o resultado. A execução pelo desktop empacotado e o Linux nativo seguem em aberto.

#### Repetição com o candidato f05.8

Em 17/11/2026, no Windows x64 build 26300, a mesma CLI oficial `1.0.99-2` e o SDK `1.0.14` repetiram as provas com os assemblies gerenciados e o SQLite nativo do ZIP `0.14.0-f05.8`, SHA-256 `362E779B4E87939DC877CEC7C33EAE1E6EEACCEC194E1BB93C3B7A8B4D049F59`. Os testes usaram diretórios descartáveis, prompts e contexto sintéticos e ferramentas desabilitadas.

| Cenário | Resultado observado |
| --- | --- |
| Sessão volátil | Houve delta de resposta e evento terminal `idle`. A sessão foi removida. |
| Sessão persistente e retomada | O SessionFs registrou três arquivos. Outro cliente retomou a sessão, confirmou sua identidade e a removeu. |
| Cancelamento após o primeiro delta | O adaptador reportou `MayHaveTakenEffect` e removeu a sessão volátil. |
| Duas conversas oficiais simultâneas | Cada conversa emitiu deltas. Cancelar a primeira gerou `OutcomeUnknown` apenas nela. A segunda concluiu. Os eventos mantiveram seus IDs de sessão e turno, nenhuma ferramenta foi chamada e as sessões foram removidas. |
| Sessão persistente reservada pelo adaptador de produção | O envio de contexto sintético pela sessão reservada retornou delta sem erro de agente. A prova removeu a sessão no encerramento. |

Os cinco testes com a CLI real passaram. Os 53 testes locais de carregamento de sessão, reserva durável de conversa, recuperação de importação e consistência do LiteDB também passaram com as bibliotecas do ZIP. Os logs `copilot-winx64-turns.log`, `copilot-isolation-candidate.log`, `copilot-reserved-production.log`, `local-recovery-bundle.log`, os hashes e os TRX estão em `tmp/fase05-candidate-f05.8/`. O ensaio usa um harness Release em Windows x64. As jornadas pelo executável distribuído e com conta em Linux seguem pendentes.

No f05.12, os cinco ensaios de turnos com a CLI oficial foram repetidos no Windows x64. A sonda validou a origem de cada evento de duas conversas simultâneas. Cancelar a primeira após o início das duas transmissões produziu resultado indeterminado apenas nela. A segunda chegou a `Completed` e ambas foram removidas do armazenamento volátil. As provas de retomada e reserva persistentes usaram raízes sintéticas separadas. [Logs do f05.12](task-05-correcoes-e-consolidacao.md#runtime-oficial-copilot-no-f0512)

### Falhas e recuperação no candidato 0.14.0-f05.3

Em 17/11/2026, no Windows x64 build 26300, o harness Release foi recompilado no snapshot do [candidato `0.14.0-f05.3`](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f053), incluindo as sondas locais usadas na rodada anterior. Somente a DLL e o PDB dos testes foram atualizados no harness de execução. As DLLs do produto e do driver MongoDB preservaram os hashes conferidos na [extração do ZIP Windows x64](task-02-jornadas-e-bson.md#mongodb-com-os-assemblies-do-candidato-0140-f053). A compilação final do harness WinML terminou com zero avisos e erros.

| Cenário e fixture | Esperado e observado |
| --- | --- |
| Consultas concorrentes, `F05LiveQueryConcurrencyProof` | Três casos passaram no MongoDB Community 8.0.34 standalone em Podman/WSL. Quando a segunda aba terminou primeiro, cada resultado e histórico manteve sua origem. Cancelar a primeira aba inativa preservou a segunda operação. Um erro injetado no primeiro `find` ficou na aba de origem, que recuperou o resultado em repetição explícita. |
| Escrita aplicada antes da resposta, `F05LiveWriteCancellationProof` | Dois casos passaram na mesma topologia. Editor e Console reportaram cancelamento após o failpoint reter a resposta. Uma leitura independente confirmou a versão `2` aplicada no MongoDB. O histórico e a auditoria do Console mantiveram a origem e o estado de conclusão desconhecida do envio confirmado. |
| Queda abrupta do primário, `F05ReplicaProof` | Um caso passou em três membros no mesmo contêiner Podman/WSL, com SCRAM-SHA-256 e `w=majority`. O `mongod` primário foi encerrado por SIGKILL no laboratório. A mesma instância do pool confirmou a gravação seguinte no novo primário em 9,04 s. O perfil de leitura recuperou os dois documentos esperados. |
| Recuperação local no LiteDB | Passaram 53 casos em `EditorKeyBindingsSessionTests`, `LiteDbAgentConversationTests`, `LiteDbImportCheckpointRecoveryTests` e `AgentChatCopilotDurableReservationTests`. A sessão ilegível e os recibos de versão futura ficaram preservados. Só uma gravação concorrente com a mesma revisão venceu. Opt-out impediu autosave atrasado de restaurar dados. A reserva de conversa foi recuperada sem reenvio automático com provider sintético. |

Os testes foram executados com `dotnet vstest` por filtro. Logs em `tmp/fase05-candidate-f05.3/`, incluindo `live-faults.log`, `crash-bootstrap.log`, `crash-app-replica.log` e `live-faults-persistence.log`. `f05-live-proof-hashes.txt` identifica os fontes das sondas e `live-test-sha.log` identifica o harness. Os 59 casos acima passaram sem falhas ou ignorados. O tempo de eleição é de uma observação local. A prova de cancelamento cobre o comportamento do cliente. A jornada gráfica do candidato segue aberta. O laboratório compartilhou um único host.

### Queda do primário entre contêineres com endereços próprios

Em 17/11/2026, a sonda Release autocontida em .NET 10.0.13 executou no quarto contêiner da rede interna do Podman no Ubuntu WSL 2. Usou as DLLs do tarball Linux x64 `0.14.0-f05.3`, com os mesmos hashes conferidos na [prova TLS](task-02-jornadas-e-bson.md#tls-com-os-assemblies-do-tarball-linux-x64). O MongoDB Community 8.0.34 usou três contêineres com endereços distintos, os nomes `node-a`, `node-b` e `node-c`, keyfile efêmero entre membros e contas SCRAM-SHA-256 de leitura e escrita. A rede ficou sem publicação de portas e sem rota IPv4 padrão. [Replica set com autenticação por keyfile](https://www.mongodb.com/docs/v8.0/tutorial/deploy-replica-set-with-keyfile-access-control/) · [Eleições no MongoDB 8.0](https://www.mongodb.com/docs/v8.0/core/replica-set-elections/)

O perfil anunciou apenas `node-a:27017` na URI. Por `MongoWorkspaceService`, o cliente descobriu os três membros e gravou o primeiro documento com `w=majority`. O leitor recuperou o documento e recebeu código 13 ao tentar inserir. O roteiro confirmou a saída 137 do contêiner que hospedava o primário antes de liberar a próxima gravação. Com o mesmo serviço e pool, essa gravação foi confirmada por maioria em `node-b` após 7,27 s. O leitor recuperou exatamente os dois documentos esperados.

Registros em `tmp/fase05-candidate-f05.3/`, com `fleet-proof.log` e `fleet-proof-dll-hashes.log`. O roteiro `fleet-proof/run.sh` eliminou os ambientes e os segredos da fixture ao final e a ausência dos contêineres e da rede foi conferida. O tempo de eleição é de uma observação local. Os quatro processos usaram namespaces de rede em um único host. A distribuição em máquinas independentes e a execução em desktop Linux nativo permanecem abertas.

### Perda e recomposição de quórum no replica set

Em 17/11/2026, a sonda Release foi publicada para Linux x64 com as DLLs extraídas do tarball `0.14.0-f05.3` de SHA-256 `DFC4235686C2ECDF2569958F124957907B37999721A04B71A09DA27E48ACA1D2`. Três membros do MongoDB Community 8.0.34 e o cliente rodaram em contêineres distintos da rede interna do Podman no Ubuntu WSL 2. O cliente usou `MongoWorkspaceService`, perfis SCRAM-SHA-256 e o mesmo pool durante toda a prova.

1. Com três membros disponíveis, a escrita do documento `_id: 1` foi confirmada com `w=majority` e relida com `readConcern=majority`.
2. O roteiro pausou os dois secundários e esperou o antigo primário reportar `isWritablePrimary=false` antes de liberar a próxima tentativa. A inserção de `_id: 2` retornou `TimeoutException` em 5,01 s, com o limite de seleção configurado em 5 s.
3. O roteiro retomou um secundário e esperou `node-a` voltar a aceitar escritas, com o outro secundário ainda pausado. Pelo mesmo pool, a leitura confirmou somente `_id: 1` antes de inserir `_id: 3` com maioria. A leitura final retornou exatamente `_id: 1` e `_id: 3`.

A execução terminou com código zero. A remoção dos contêineres, da rede e do diretório temporário com os segredos da fixture foi confirmada. Os registros em `tmp/fase05-candidate-f05.3/` incluem `quorum-proof.log`, `quorum-proof-hashes.log`, `quorum-proof-cleanup.log` e os fontes em `quorum-proof/`. A prova cobre uma operação iniciada após a perda confirmada de quórum, em contêineres de um único host. A queda de máquinas independentes continua em aberto. [Perda de maioria no MongoDB 8.0](https://www.mongodb.com/docs/v8.0/tutorial/troubleshoot-replica-sets/#socket-exceptions-when-rebooting-more-than-one-secondary)

### Timeout e recuperação em duas abas no Windows nativo

Em 17/11/2026, no Windows x64 build 26300, um harness Release abriu a janela Avalonia com as DLLs do ZIP `0.14.0-f05.3`, SHA-256 `753A57D3C276E526EDA4F2D106FEF53DBDE1F43D0B5A12F6C9F61EA798A3C317`. Usou um workspace LiteDB sintético e MongoDB Community 8.0.34 standalone em contêiner Podman/WSL, com porta publicada apenas em loopback.

A sonda abriu duas coleções pelo Explorer. Cada aba ficou sem resultado até o acionamento explícito do botão **Executar** pelo peer de automação. O failpoint do servidor reteve por 4,5 s apenas o próximo `find` da origem A e devolveu o código 50. Depois de confirmar que o servidor recebeu o `find`, a sonda selecionou a origem B e iniciou sua consulta. B terminou primeiro e manteve seu documento e seleção quando A falhou.

Ao voltar a A, a área **Erros** mostrou **Tempo limite excedido** em um campo somente leitura, com o destino de A preservado no cabeçalho. Uma nova execução explícita na mesma aba conservou o texto da consulta, limpou o erro e mostrou apenas o documento de A. B manteve o seu próprio documento. A janela encerrou com código zero e o roteiro removeu o contêiner descartável.

Em `tmp/fase05-candidate-f05.3/`, `Run-MongoGuiTimeout.ps1` prepara a fixture, `mongo-gui-timeout-proof.cs` descreve as asserções e os logs `mongo-gui-timeout.log` e `mongo-gui-timeout-hashes.log` identificam o resultado e o candidato. Os PNGs da janela foram inspecionados em 1920×1200 pixels. `mongo-gui-timeout.png` tem SHA-256 `BE90834E5E089A9D84472A42B480CDF7027CD843E7924E2F3F341B77720B12D7` e `mongo-gui-recovery.png` tem SHA-256 `D4ADAF559332B41A7ECD8ECB11904D892306FB0351C76BA90D7622B522E3AC4B`.

### Perda real de quórum no Console Windows

Em 17/11/2026, a janela nativa foi aberta no Windows x64 build 26300 com o mesmo ZIP `0.14.0-f05.3` e um workspace LiteDB sintético. O MongoDB Community 8.0.34 rodou como três processos em um contêiner Podman no Ubuntu WSL 2, sem autenticação e com portas publicadas somente em loopback. O roteiro inseriu o documento de referência com `w=majority` e o Console o releu com `readConcern=majority`.

O roteiro suspendeu os dois secundários e confirmou `isWritablePrimary=false` no terceiro membro. Ao acionar **Executar** na aba de origem, o resultado anterior foi limpo e a área **Erros** exibiu **Tempo limite excedido** após 30,15 s. O Console usa o limite padrão de 30 s da aba para o turno e para a seleção de servidor. Depois que um secundário foi retomado e o servidor voltou a reportar `isWritablePrimary=true`, uma nova execução explícita releu o documento anterior, limpou o erro e preservou a aba, o texto e a origem. A prova passou com código zero. O contêiner da fixture foi removido.

Os PNGs de 1920×1200 foram inspecionados. `mongo-gui-quorum-error.png` tem SHA-256 `15B87E567E8586C2BBB1907ADBD95D39BC3933C49D3CE6E2C8F813272D16BDCB` e `mongo-gui-quorum-recovered.png` tem SHA-256 `1FEC3F062291807B55DA5BF71AA74F871F0C16CD86C93AC0B85227E378D9668B`. Em `tmp/fase05-candidate-f05.3/`, `Run-MongoGuiQuorum.ps1` e `mongo-gui-quorum-proof/` reproduzem o cenário. `mongo-gui-quorum.log` registra a perda e a recuperação, e `mongo-gui-quorum-hashes.log` registra as DLLs conferidas. O cenário gráfico cobre leitura no Console. A execução pelo binário distribuído e os hosts independentes continuam em aberto.

### Escrita confirmada sem quórum no Console Windows

Em 17/11/2026, a janela nativa no Windows x64 build 26300 usou os mesmos assemblies do ZIP `0.14.0-f05.3` e a mesma topologia de laboratório. Com os dois secundários suspensos e `isWritablePrimary=false` confirmado pelo servidor, a sonda acionou **Executar** para `insertOne` com `w=majority`. O diálogo mostrou o banco, a coleção e a operação. O foco inicial ficou em **Cancelar** e a sonda acionou **Executar** pelo peer de automação.

O Console exibiu **Tempo limite excedido** após 10,10 s na primeira rodada. O histórico preservou o destino e registrou **Tempo limite**. A auditoria identificou a operação confirmada como de conclusão desconhecida. Após retomar um secundário, o `mongosh` confirmou por leitura de maioria que apenas o documento anterior estava presente. A repetição explícita exigiu outra confirmação, retornou `acknowledged: true` e registrou o sucesso em uma entrada de histórico separada. A auditoria guardou a confirmação de cada tentativa e um único registro de conclusão. A releitura por maioria encontrou os dois documentos esperados, com seus valores conferidos.

Em `tmp/fase05-candidate-f05.3/`, `Run-MongoGuiQuorumWrite.ps1` orquestra a prova e `mongo-gui-quorum-proof/WriteProof.cs` contém as asserções da janela. `mongo-gui-quorum-write-first.log` e `mongo-gui-quorum-write.log` registram duas execuções aprovadas, ambas com código zero. Entre elas, a sessão de execução foi interrompida e o contêiner encerrado foi removido. Seu log parcial está em `mongo-gui-quorum-write-interrupted.log`. A repetição final capturou a janela antes de a sonda consultar o histórico, preservando o estado da operação no rodapé. Os PNGs de confirmação, timeout e resposta foram inspecionados.

| Captura | SHA-256 |
| --- | --- |
| `quorum-01-confirmacao.png` | `45652284B3CFAD488D9226C80C1BE46D3B7F804FCF2A19A46686E30F7088A88F` |
| `quorum-02-escrita-timeout.png` | `14F6B9F7EFEA54A0F7E8EFB1F8E23CA744901DB3E6F5425FE95D16AE09E26FA7` |
| `quorum-03-escrita-recuperada.png` | `79A3DF24200F70DB8514B3AE85E60A63479194ED7BD935424525968EABA25BCD` |

A prova usa um único host e cobre o Console com assemblies do pacote em uma janela nativa.

### Abertura do Explorer após testar a conexão

Em 17/11/2026, a [sonda do cofre pelo Studio](task-02-jornadas-e-bson.md#teste-da-conexão-pelo-studio-linux-x64) foi ampliada no portátil Linux x64 `0.14.0-f05.7`. Depois de cancelar e recuperar a autenticação no MongoDB 8.0.34, **Abrir conexão** fechou o seletor, mas o Explorer mostrou “Perfil alterado ou removido” e perdeu a conexão. A recarga comparava o perfil do nó com o persistido, incluindo `LastConnectedAt`, mesmo quando **Testar conexão** só havia atualizado esse horário.

A recarga passou a desconsiderar a diferença desse horário para decidir se o nó precisa ser invalidado. A comparação continua incluindo URI, geração e restrições do perfil. A atualização da lista e da aba ainda recebe o perfil persistido. A regressão com LiteDB descartável reproduziu a troca indevida do nó antes da correção e, depois dela, confirmou conexão, seleção, banco no Explorer e aba conectada. Os 30 testes focados passaram, incluindo a invalidação ao editar o destino e a atualização da política de somente leitura.

Em `tmp/fase05-candidate-f05.7/`, `linux-keyring-studio-x64/studio.log` registra a falha do executável. `reload-profile-before.log` e `reload-profile-after.log` registram a prova com o LiteDB descartável.

No [portátil Linux x64 corrigido](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f058), a sonda repetiu o cancelamento, o desbloqueio e a autenticação. Depois de **Abrir conexão**, o Explorer manteve `F05 reader · conectada`, mostrou o banco `f05keyring` e o Console manteve o mesmo destino. O PNG `explorer.png` de 1440×1000 foi inspecionado, com SHA-256 `84EF9A802436DDC4A3338EE93BE8AE4319B21DE1F41ADC5B4721D0B4AC7CAE8A`. A árvore AT-SPI, a captura e `studio.log` estão em `tmp/fase05-candidate-f05.8/linux-keyring-studio-x64/`. A execução usou Ubuntu 24.04 com Xvfb em Podman/WSL.

O portátil Linux ARM64 repetiu o resultado em Ubuntu 24.04 com QEMU/Xvfb. A sonda aguardou a janela X11 do processo antes de consultar o barramento AT-SPI. Confirmou o mesmo nome acessível, o estado conectado e o destino do Console. O PNG inspecionado tem SHA-256 `20AD5F3741A2C5552AC13A0894522BAD2AD7EE93B681DEEFD7296CA3C9B1D8C1`. Os registros estão em `tmp/fase05-candidate-f05.8/linux-keyring-studio-arm64/`. O processo `gcr-prompter` emitiu diagnósticos de ATK durante o desbloqueio e o ensaio concluiu com código zero. A homologação em desktop nativo e com leitor de tela segue pendente.

### Conflito de edição na janela Linux x64

Em 17/11/2026, a [jornada SCRAM do portátil f05.9](task-02-jornadas-e-bson.md#edição-após-projeção-com-scram-no-portátil-linux-x64) foi repetida em Ubuntu 24.04 x64 com Podman no WSL 2, Xvfb e MongoDB standalone descartável 8.0.34. O Studio abriu a edição integral de `_id:1` a partir do resultado projetado. Enquanto a janela de confirmação estava aberta, um processo mongosh autenticado escreveu o estado **atualização concorrente**. Só depois de confirmar que o servidor modificou exatamente um documento o roteiro acionou **Confirmar** no Studio.

O esperado era preservar a atualização concorrente e informar o conflito. A janela exibiu “O documento mudou ou foi removido após a leitura. Atualize a página antes de tentar novamente.” A releitura independente confirmou **atualização concorrente**, com o `Int64` `9007199254740993`, o UUID BSON de subtipo `04` e os demais campos preservados. O Studio voltou a consultar e exportar Extended JSON no seletor GTK. O ensaio terminou com código zero.

`tmp/fase05-candidate-f05.9/linux-document-studio-x64-atomic-conflict/` contém `studio.log`, `readback.json` e a captura inspecionada `edit-result.png`. O ensaio cobre o conflito após a leitura integral e antes de confirmar a edição, em um servidor standalone e uma sessão X11 isolada.

O portátil Linux x64 f05.15 repetiu o conflito. O mongosh confirmou o estado escrito pelo processo concorrente, e a captura inspecionada mostrou a mensagem de conflito na janela de edição. [Projeção e edição no f05.15](task-02-jornadas-e-bson.md#projeção-e-edição-no-f0515)

### Sessão ilegível e recuperação no portátil Linux

Em 17/11/2026, o executável do [candidato f05.9](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f059) foi exercitado em Ubuntu 24.04.5, Podman no WSL 2 e Xvfb. A sonda verificou o SHA-256 do tarball, semeou um perfil, históricos, uma consulta favorita e um rascunho vinculado a um arquivo, migrou a cópia válida para a versão 2 e preparou uma fixture com versão de sessão futura. No x64, o Studio expôs pelo AT-SPI **Não foi possível recuperar a sessão**. Ao fechar, **Cancelar** dispensou o diálogo **Sessão não salva** e manteve o processo. Na segunda tentativa, **Fechar sem recuperar** encerrou com código zero.

Os hashes de todos os documentos BSON existentes, incluindo `workspaceSession/current`, foram idênticos antes e depois. A mudança no arquivo LiteDB veio da criação da coleção vazia `agentChannels`. Em uma cópia do LiteDB inicial, chamar `RecoverPendingChannelsAsync` dos assemblies extraídos do mesmo tarball reproduziu exatamente o SHA-256 `25E0635291EC5DBA6CE8C08016546FD79FAB7B167C2B8AD1DCF98049380A4060` observado após o fechamento. A recuperação de credenciais de inicialização chama esse método, que cria o índice do canal. A sonda confirmou que o proprietário ainda recusava carregar a versão futura ou salvá-la por cima.

Após restaurar a cópia válida, o processo reabriu a aba `consulta.js` com o texto do rascunho, o destino original e o tema escuro. A leitura pelo proprietário voltou a confirmar o perfil, os históricos e a sessão após o fechamento. `tmp/fase05-candidate-f05.9/linux-session-recovery-x64-diagnostic/` contém `run.log`, `agent-channel-repro.log`, os hashes dos documentos e os PNGs inspecionados do aviso e do rascunho. A primeira asserção do roteiro comparava o arquivo LiteDB inteiro e falhou diante da criação do índice. A repetição mediu o conteúdo preservado e isolou a origem da diferença física.

O tarball ARM64 repetiu o percurso com QEMU. O cancelamento preservou a janela e os dois fechamentos efetivos terminaram com código zero. Todos os documentos BSON permaneceram iguais durante o fechamento da sessão ilegível. A recuperação dos canais, isolada em uma cópia, reproduziu o SHA-256 `06AE21451670F4A0AEB11114D90420725C509991AC9B4F529EF1E886D48531FF` do LiteDB após o fechamento. Com a cópia íntegra restaurada, o AT-SPI confirmou o rascunho e a sonda releu a sessão. O log, os catálogos LiteDB e a captura do rascunho inspecionada estão em `tmp/fase05-candidate-f05.9/linux-session-recovery-arm64-diagnostic/`. Os roteiros dos dois ensaios estão em `tmp/fase05-candidate-f05.9/linux-session-shared/`.

No snapshot Release f05.9 também passaram os 53 casos selecionados de sessão, conversas LiteDB, recuperação de recibos de importação e reserva durável Copilot. `tmp/fase05-candidate-f05.9/session-recovery-tests.log` e o TRX `TestResults/SessionRecovery/result.trx` no staging registram a execução. A prova gráfica foi feita em Xvfb. A homologação em desktop nativo permanece aberta.

### Edição e recuperação de sessão ilegível no f05.12

Em 17/11/2026, a sonda criou um workspace LiteDB sintético com perfil somente leitura, históricos, tema e uma aba `consulta.js` ligada a `catalogo.pedidos`. A sessão versão 1 foi migrada para a versão 2. A sonda guardou a cópia íntegra e colocou versão 3 no snapshot de teste para provocar a recusa de leitura.

O Studio exibiu o aviso de recuperação, aceitou um rascunho temporário no editor e mostrou **Sessão não salva** ao fechar. **Cancelar** manteve a janela e o texto temporário. Após uma nova tentativa escolhendo **Fechar sem recuperar**, os hashes por documento LiteDB continuaram idênticos. A recuperação de canais executada de forma isolada sobre uma cópia reproduziu o SHA-256 do arquivo pós-fechamento. A sonda confirmou que o proprietário rejeitava ler e sobrescrever o snapshot de versão futura e preservava seu JSON original.

Ao restaurar a cópia íntegra, a aplicação recuperou a aba e o rascunho originais. A sonda conferiu destino, perfil, tema, históricos e arquivo de script após o fechamento. No Windows x64 build 26300, a prova usou janelas Win32 com os assemblies do ZIP f05.12, controles invocados pela sonda e uma base sintética explícita. Nos dois RIDs Linux, a prova usou os executáveis dos tarballs auditados em X11/Xvfb com Ubuntu 24.04.5 no WSL 2, edição via teclado automatizado e leitura pelo AT-SPI. O ARM64 rodou sob QEMU.

As três rodadas terminaram com código zero. Os logs, os hashes por documento e as capturas inspecionadas estão em `windows-unreadable-session-7dc0d6de/`, `linux-session-recovery-x64-48a02803/` e `linux-session-recovery-arm64-63cb3388/`, sob `tmp/fase05-candidate-f05.12/`. A reabertura pelo executável Windows em perfil descartável e a homologação em desktop Linux nativo continuam abertas.

A seleção Release do f05.12 aprovou 110 testes de integração de sessões, recibos, reservas e armazenamento de conversas. Um caso auxiliar foi ignorado na execução direta porque é o subprocesso iniciado pelo teste pai de terminação abrupta, que passou. O log é `tmp/fase05-candidate-f05.12/session-recovery-release.log` e o TRX fica em `TestResults/SessionRecovery/result.trx` no staging do snapshot.

### Salvar o rascunho em arquivo com a sessão ilegível

Em 17/11/2026, o portátil Linux x64 f05.12 repetiu o cenário de versão incompatível em Ubuntu 24.04.5, WSL 2 e Xvfb. Após cancelar o aviso de fechamento, a sonda abriu **Salvar script** no GTK. Escape fechou o seletor e preservou o texto do editor sem criar arquivo. Na segunda abertura, o seletor gravou `rascunho-protegido.js`. A comparação confirmou os bytes UTF-8 esperados e a aba assumiu o nome do arquivo.

O Studio ainda exibiu o aviso de sessão não salva ao fechar. Depois da saída explícita, a comparação dos hashes por documento confirmou a preservação do snapshot ilegível, do perfil e dos históricos anteriores. A gravação acrescentou uma entrada em `scriptHistory`. Ao restaurar a cópia íntegra, a aplicação reabriu o rascunho e o destino originais. Logs, inventários por documento, cópia do script sintético e PNGs inspecionados em `tmp/fase05-candidate-f05.12/session-file-save-x64-9824eaf3/`.

O portátil ARM64 auditado repetiu a jornada sob QEMU com código zero. O arquivo gravado nos dois RIDs teve SHA-256 `ae5732436dbb548ecc78fa6e970e590391b6e43325c8997a9daeb5bfd505814c`. No ARM64, uma comparação adicional confirmou o mesmo hash após restaurar o workspace e reabrir a sessão. Logs e PNG inspecionado em `tmp/fase05-candidate-f05.12/session-file-save-arm64-80b22faa/`. A prova foi feita em laboratório com Xvfb. A homologação em desktop Linux nativo permanece aberta.

A seleção Release dos adaptadores de arquivos, persistência de texto, conflitos e navegação aprovou 31 testes de integração e sete unitários. Os registros `session-file-save-IntegrationTests.log` e `session-file-save-UnitTests.log` estão no mesmo diretório do candidato.

### Sessão ilegível no f05.15

Em 17/11/2026, a prova repetiu a migração de sessão LiteDB da versão 1 para a versão 2 e simulou uma sessão ilegível com a versão futura 3. Na janela Win32 com os assemblies do ZIP Windows x64 f05.15, em build 26300 e com uma base sintética explícita, **Cancelar** manteve a janela e o rascunho temporário. Depois de **Fechar sem recuperar**, a comparação de todos os documentos permaneceu igual. A recuperação isolada dos canais produziu o mesmo SHA-256 do arquivo após a saída. A sonda confirmou que a versão futura continuava protegida contra leitura e sobrescrita. Com a cópia íntegra restaurada, a janela voltou à aba `consulta.js`, ao rascunho, ao destino `catalogo.pedidos` e ao tema escuro. Logs e PNGs inspecionados em `tmp/fase05-candidate-f05.15/windows-unreadable-session-d3b6c583/`.

O executável do portátil Linux x64 f05.15 repetiu a jornada em Ubuntu 24.04.5 com WSL 2 e Xvfb. No seletor GTK, Escape preservou o texto e deixou o arquivo ausente. Na segunda tentativa, **Salvar** gravou `rascunho-protegido.js` em UTF-8. Ao fechar sem recuperar, todos os documentos preexistentes foram preservados e foi criada uma entrada no histórico de scripts. A cópia íntegra restaurou o rascunho original, e o arquivo separado manteve o SHA-256 `AE5732436DBB548ECC78FA6E970E590391B6E43325C8997A9DAEB5BFD505814C`. Logs, inventários e PNG em `tmp/fase05-candidate-f05.15/session-file-save-x64-d24ea1aa/`.

O portátil Linux ARM64 repetiu a mesma jornada sob QEMU, recuperou a aba e o rascunho e produziu o mesmo SHA-256 para o arquivo separado. Os dois processos de cada RID terminaram com código zero. Logs e captura inspecionada em `tmp/fase05-candidate-f05.15/session-file-save-arm64-f5689187/`. O executável Windows em perfil descartável e a homologação em desktops Linux nativos seguem pendentes.

A seleção Release do snapshot f05.15 aprovou 110 testes de integração de sessões, recibos, reservas duráveis e armazenamento de conversas. O único teste ignorado na seleção direta é o processo auxiliar exercitado pelo teste pai de terminação abrupta, que passou. Registro `tmp/fase05-candidate-f05.15/session-recovery-release.log` e TRX `TestResults/SessionRecovery/result.trx` no snapshot.

### Importação interrompida no Windows x64 f05.15

Em 17/11/2026, a janela Ferramentas usou os assemblies do ZIP Windows x64 f05.15 no build 26300 e MongoDB 8.0.34 descartável em loopback. A sonda encerrou o processo após a confirmação de `BulkWrite`, antes de atualizar o recibo. A reabertura encontrou o checkpoint em `Prepared` com zero documentos no contador local e três documentos BSON conferidos no MongoDB. O painel recusou recomeçar com o destino ocupado e manteve os três documentos. Depois que a sonda esvaziou explicitamente o destino descartável e confirmou o reinício, a releitura recuperou os três documentos com o BSON esperado e o recibo saiu do painel sem recarga manual. O contêiner foi removido. Logs e PNGs inspecionados em `tmp/fase05-candidate-f05.15/windows-import-crash-46076907/`.

O ensaio equivalente com pacote lógico exercitou também a recusa de um plano de restauração alterado após a reabertura e a recuperação do índice, da view e do validador com o plano original. [Reinício de pacote lógico no f05.15](task-02-jornadas-e-bson.md#reinício-de-pacote-lógico-no-windows-x64-f0515)

### Conflito de gravação de script no f05.12

Em 17/11/2026, a sonda abriu um arquivo sintético, editou o rascunho e fez um segundo processo alterar o arquivo em disco. Ao salvar, o Studio exibiu **Arquivo alterado externamente**. **Cancelar** no aviso e **Cancelar** na confirmação de descarte preservaram a edição no editor e os bytes gravados pelo outro processo. **Recarregar**, seguido de **Continuar**, substituiu o texto do editor pela versão externa e deixou o arquivo intacto. Depois de uma segunda alteração externa, **Sobrescrever** gravou os bytes da edição atual mediante escolha explícita.

No Windows x64 build 26300, a janela Win32 usou os assemblies do ZIP f05.12 e um workspace sintético. A sonda acionou os controles do diálogo e verificou a marca de alteração, o texto no editor e o arquivo em cada etapa. O processo terminou com código zero. Logs e capturas em `tmp/fase05-candidate-f05.12/windows-script-conflict-e99e8991/`.

No portátil Linux x64 auditado, a sonda abriu o script pelo seletor GTK e conferiu o texto da aba pelo AT-SPI em Ubuntu 24.04.5, WSL 2 e Xvfb. A primeira tentativa aguardou a aba após enviar o caminho ao seletor, que permaneceu aberto. A repetição selecionou o arquivo na lista do GTK, executou todas as decisões e encerrou com código zero. `tmp/fase05-candidate-f05.12/script-conflict-x64-7e5bf35b/` reúne o log, os PNGs e o arquivo sintético final.

O portátil Linux ARM64 auditado repetiu a jornada sob QEMU, também com seleção pela lista do GTK e código zero. O primeiro roteiro parou no seletor antes de exercitar a gravação. O log e as capturas da repetição estão em `tmp/fase05-candidate-f05.12/script-conflict-arm64-965dbc4f/`. O SHA-256 do arquivo final foi `4a4f10c16437bf609cfee5f2bcbd4ff1dff39bfb680bbf07a009ffbf0151c5cc` nos três ambientes. A rodada Release de arquivos também confirmou que uma alteração externa com tamanho e timestamp iguais produz conflito. A homologação em desktops Linux nativos e pelo executável Windows em perfil descartável continua aberta.

### Opt-out de rascunhos no portátil Linux x64

Em 17/11/2026, o [tarball Linux x64 do f05.10](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0510), SHA-256 `DBB26D063DEB9D80A0C843F5B74858CC2DEACA99911BA7DF1780294FF1F56295`, abriu em Ubuntu 24.04.5 com WSL 2 e Xvfb. A sonda preparou, com as bibliotecas extraídas do executável, um LiteDB descartável com dois perfis e dois rascunhos com texto e destino distintos. A prova não dependeu de servidor MongoDB.

Em **Preferências**, a sonda desmarcou **Recuperar rascunhos desta conexão** para o perfil da aba ativa e manteve a recuperação global habilitada. No fechamento, confirmou **Descartar** para a aba excluída. A releitura pelo proprietário LiteDB, depois da saída do Studio, encontrou os dois perfis e somente o rascunho permitido, com texto, modo e banco originais. Na reabertura, esse rascunho apareceu no Console. A sonda então desativou a recuperação global e confirmou o descarte ao fechar. A releitura confirmou a preferência global desabilitada e zero rascunhos, sem alterar a lista de perfis. A terceira abertura mostrou um Console inicial sem conexão.

As capturas `per-profile-opt-out.png`, `retained.png` e `after-global-reopen.png` foram inspecionadas. O resultado `DRAFT POLICY PASS` e os registros estão em `tmp/fase05-candidate-f05.10/draft-policy-x64-0640c8cc/`. Nas tentativas iniciais, a sonda ajustou o item de menu e passou a rolar o diálogo até **Concluir** antes de pedir o fechamento. A prova cobre fechamento normal e releitura do snapshot persistido em laboratório. Os testes de autosave atrasado e de concorrência continuam vinculados aos [testes de recuperação](#falhas-e-recuperação-no-candidato-0140-f053).

### Duas abas no executável Linux x64 f05.9

Em 17/11/2026, o [portátil Linux x64 f05.9](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f059) foi aberto em Ubuntu 24.04 com Podman no WSL 2 e Xvfb. O roteiro conferiu o SHA-256 do tarball e abriu duas abas para coleções distintas do mesmo perfil SCRAM-SHA-256 e banco. O MongoDB 8.0.34 standalone descartável permaneceu em uma rede local isolada sem porta publicada. Um failpoint de ocorrência única atrasou apenas o `find` de `f05keyring.records` em 22 segundos. O servidor confirmou a entrada da consulta no failpoint antes da troca de aba. [Filtro por namespace no MongoDB 8.0.34](https://github.com/mongodb/mongo/blob/r8.0.34/src/mongo/db/commands.cpp#L629) · [Protocolo do failpoint](https://github.com/mongodb/mongo/wiki/The-failCommand-fail-point)

Na primeira rodada, a segunda aba, originada da coleção `secondary` pelo Explorer, exibiu seu resultado em 6.557 ms a partir do disparo da primeira. As capturas mostram a aba `secondary` ativa enquanto a primeira consulta ainda aparece em andamento e após a conclusão. Os dois textos de resultado lidos pelo AT-SPI na segunda aba têm o mesmo SHA-256. Ao voltar à primeira, a resposta tinha apenas o marcador da coleção `records`. O cenário passou. Registros `tmp/fase05-candidate-f05.9/linux-concurrency-late-response/run.log`, `alpha-result.txt`, `beta-before-alpha.txt`, `beta-after-alpha.txt` e PNGs inspecionados `beta-first.png` e `beta-after-alpha.png`.

Na rodada de cancelamento, **Cancelar operação em destaque** foi acionado com `secondary` ativa enquanto `records` seguia no failpoint. O resultado de `secondary` manteve o hash original após o cancelamento e depois do atraso configurado. Ao voltar para `records`, a aba mostrava **Execução interrompida** e a mensagem sobre efeitos enviados ao servidor. Passado o atraso, ela continuou sem resultado. A prova cobre o cancelamento no cliente. Os textos, logs e PNGs inspecionados estão em `tmp/fase05-candidate-f05.9/linux-concurrency-cancel-background/`.

Na rodada de erro, o failpoint devolveu o código 2 apenas ao `find` atrasado. A segunda aba manteve seu resultado e continuou ativa quando o rodapé informou erro. Na primeira aba, **Erros** exibiu o código 2 e orientou revisar o destino daquela aba. Uma nova execução explícita na primeira aba devolveu apenas os dados de `records`. A segunda retornou o mesmo texto de resultado ao ser selecionada novamente. Os textos, logs e a captura do erro estão em `tmp/fase05-candidate-f05.9/linux-concurrency-server-error/`.

As três rodadas passaram com código zero. O roteiro local `tmp/fase05-candidate-f05.9/Test-LinuxConcurrency.ps1` seleciona cada caso via `-attempt`. Esta prova cobre duas coleções no mesmo perfil e banco no executável empacotado. O ensaio anterior com view models cobre perfis e bancos distintos. A homologação em desktop Linux nativo segue aberta.

### Duas abas no executável Linux x64 f05.15

Em 17/11/2026, o executável do tarball Linux x64 f05.15 foi exercitado em Ubuntu 24.04 com Xvfb no WSL 2, em três instâncias descartáveis de MongoDB 8.0.34 standalone. Cada instância usou SCRAM-SHA-256 e rede Podman própria, sem porta publicada. A sonda de preparação de perfil reutilizou o adaptador Secret Service do f05.6. O executável f05.15 abriu o cofre GNOME, exibiu o erro ao cancelar o desbloqueio e conectou após o desbloqueio. O servidor confirmou que o `find` da coleção `records` entrou no failpoint de 22 segundos antes da troca de aba.

Com resposta atrasada, a aba `secondary` mostrou seu resultado em 7.548 ms após o disparo de `records`. A conclusão de `records` atualizou somente a aba de origem. Ao acionar **Cancelar operação em destaque** com `secondary` ativa, a aba de origem passou a mostrar **Execução interrompida** e permaneceu sem resultado após o atraso do servidor. Na terceira rodada, somente a aba de origem recebeu o código 2 do MongoDB e recuperou seu resultado após uma nova execução explícita. Em todas as rodadas, o texto do resultado de `secondary` manteve o mesmo SHA-256 antes e depois da resposta, do cancelamento ou do erro e retry.

As três sondas encerraram com código zero e as redes e os contêineres foram removidos. Logs, textos AT-SPI e PNGs inspecionados em `tmp/fase05-candidate-f05.15/linux-concurrency-late-response/`, `linux-concurrency-cancel-background/` e `linux-concurrency-server-error/`. O cancelamento foi comprovado no cliente e a homologação em desktop Linux nativo permanece aberta. [Troca e queda do primário no f05.15](task-02-jornadas-e-bson.md#troca-e-queda-do-primário-no-f0515)

### Cancelamento de sugestão no editor Windows x64

Em janela nativa com os assemblies do f05.11, Escape descartou a primeira solicitação do Small INT8 enquanto o editor informava geração. O buffer permaneceu idêntico e nenhuma prévia apareceu durante 15,1 segundos de observação. A nova solicitação exibiu e aplicou o preenchimento esperado. [Execução e limites](task-05-correcoes-e-consolidacao.md#cancelamento-da-sugestão-cpu-no-windows-x64-f0511)

Com os módulos ONNX do mesmo candidato, os dois modelos CPU devolveram indicação nativa de término em `AppendTokens` após o sinal, em Windows x64 e WSL 2 x64. No runtime do Studio, o trabalhador encerrou sem entregar tokens e o pedido seguinte reproduziu o controle. [Registros da interrupção ONNX](task-05-correcoes-e-consolidacao.md#interrupção-do-onnx-em-cpu-no-f0511)

### Conflito de gravação nos portáteis Linux f05.13

Em 17/11/2026, o seletor GTK abriu o script sintético nos dois executáveis extraídos dos tarballs auditados. O ensaio rodou em Ubuntu 24.04.5, WSL 2 e Xvfb, com QEMU para ARM64. O AT-SPI confirmou a aba, o texto e os controles de confirmação. Cancelar a decisão de gravação e cancelar a recarga preservaram o rascunho e os bytes externos. Confirmar a recarga substituiu o texto do editor pela versão externa. Sobrescrever gravou os bytes locais solicitados. Ambos os processos encerraram com código zero e o arquivo final teve SHA-256 `4A4F10C16437BF609CFEE5F2BCBD4FF1DFF39BFB680BBF07A009FFBF0151C5CC` nos dois RIDs.

Logs, capturas e arquivo sintético final estão em `tmp/fase05-candidate-f05.13/script-conflict-x64-c910b9c0/` e `tmp/fase05-candidate-f05.13/script-conflict-arm64-50dff584/`. As capturas inspecionadas mostram o diálogo com as três decisões e o estado de gravação concluída após sobrescrever. O desktop Linux nativo segue pendente.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial. O estado dos requisitos continua no catálogo MVP.
