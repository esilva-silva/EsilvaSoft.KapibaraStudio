# F05-T02 — Homologar jornadas MongoDB e BSON

**Estado de execução:** rodadas de laboratório desde 16/11/2026. A jornada de consulta, edição e exportação Extended JSON passou no desktop Windows x64 com MongoDB standalone. As demais combinações e o aceite completo permanecem abertos. **Versão-alvo:** v0.14.0.

**Requisitos relacionados:** MVP-001..015. **Entregas oficiais:** F05-E02.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-05-v0.14.0.md)

## Objetivo e dependências

Homologar jornadas MongoDB e BSON, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F05-T01](../fase-05-v0.14.0/task-01-matriz-de-suporte.md).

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

- [ ] Executar conectar → navegar → consultar → editar → salvar/exportar com MongoDB descartável em cada combinação aplicável.
- [ ] Cobrir filtro, projeção, ordenação, paginação, contagem, distinct, Console/aggregate e gestão de índices/views/validadores.
- [ ] Validar BSON/Extended JSON/UUID, conflitos concorrentes, somente leitura e projeção sem edição integral indevida.
- [ ] Homologar importação JSON/NDJSON/CSV e pacotes lógicos, exportação da página carregada, arquivos/histórico/consultas salvas e workspace.
- [ ] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [ ] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Jornadas atingem o destino correto e preservam tipos, limites, permissões e confirmações em ambientes reais; transferência lógica não é chamada de backup operacional.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot | Candidato anterior `0.13.0-f04.5`, base `1810888` com alterações da Fase 04, suíte Release da árvore isolada. A rodada deverá ser repetida no snapshot final da Fase 05. |
| Data e ambiente | 16/11/2026, Codex. Windows x64 build 26300. MongoDB Community 8.0.34 amd64 em contêineres descartáveis no Ubuntu WSL 2/Podman, com porta publicada só em loopback. |
| Resultado e limites | Cinco testes de integração do Studio passaram no standalone sem autenticação. Uma sonda de negação RBAC via driver passou no standalone com SCRAM-SHA-256. A rodada usa servidor real e inclui uma jornada do Studio em Avalonia Headless. |

### Primeira rodada com MongoDB descartável

Foram usados contêineres distintos para os testes sem autenticação e autenticados. A publicação da porta em loopback foi confirmada antes do opt-in. `dotnet test` foi executado no projeto de integração em `Release --no-restore --no-build`, com `KAPIBARA_F6_LIVE_MONGO=1` e URI local da fixture. As instâncias foram encerradas ao final da execução.

| Fixture selecionada no filtro | Esperado e observado |
| --- | --- |
| `LocalMongoDatabaseImportPreviewIntegrationTests` | A prévia leu o manifesto sintético e bloqueou a colisão no namespace de destino. |
| `LocalMongoDesktopImportRecoveryIntegrationTests` | Os comandos Desktop reconheceram a importação interrompida após reabrir o proprietário LiteDB e reiniciaram a importação elegível. |
| `LocalMongoLiteDbStandaloneImportRestartIntegrationTests` | Após reiniciar o proprietário LiteDB, o recibo persistido permitiu recomeçar a importação no banco descartável. |
| `LocalMongoUpsertIntegrationTests` | Upsert substituiu o documento sintético correspondente e inseriu o novo documento no destino esperado. |
| `LocalMongoViewMaterializationIntegrationTests` | Apenas documentos da view sintética foram materializados. O catálogo da view foi preservado durante a operação e a fixture foi removida ao final. |
| `LocalMongoRbacDenialIntegrationTests` | Com autorização habilitada, a conta sintética sem papéis recebeu `Unauthorized (13)` em `find` e `listCollections` via driver. A remoção da conta foi confirmada por leitura. |

Resultados locais em `tmp/fase05-t01-mongo/app-standalone.log` e `app-rbac.log`. Seis aprovações, zero falhas e zero ignorados nas duas execuções selecionadas. A prova RBAC confirma a resposta do servidor via driver. A jornada com o perfil restrito no Studio ainda precisa ser exercitada. Permanecem abertos o ciclo completo de uso diário por ambiente, round-trip BSON/UUID na edição e exportação, conflitos concorrentes, combinações de autenticação/topologia restantes e a interface nativa.

### Jornada BSON e correção de conflito por tipo

Em 16/11/2026, no host Windows x64 build 26300, a sonda `F05LiveBsonProof` usou a árvore isolada de `1810888` com alterações do candidato `0.13.0-f04.5`. O servidor alvo foi MongoDB Community 8.0.34 amd64 em contêiner descartável standalone em WSL 2/Podman, acessado por loopback. A sonda usou serviços e view models normais, sem abrir janelas nativas.

- A jornada conectou, listou banco e coleção, consultou pelo Console, impediu a edição da projeção e editou o documento completo. O readback confirmou UUIDs dos subtipos 4 e 3, texto semelhante a UUID, Int64, Decimal128 e data. O exportador preservou o BSON no Extended JSON e limitou JSON e CSV à página carregada. A edição de uma cópia desatualizada e a tentativa de gravar com perfil somente leitura foram barradas.
- Antes da correção, trocar um `Int32` por `Int64` de mesmo valor entre a última leitura e a substituição permitiu sobrescrever a mudança. A condição gerada comparava apenas o snapshot por igualdade de valores. O MongoDB agrupa os tipos numéricos para essa comparação. [Comparação BSON](https://www.mongodb.com/docs/manual/reference/bson-type-comparison-order/)
- A condição atômica passou a comparar também os tipos BSON equivalentes por valor, percorrendo documentos e arrays por posição. Após a correção, a substituição foi recusada tanto em campo direto como em campo literal com ponto dentro de um array. A exclusão também foi recusada no segundo cenário. O servidor preservou o documento alterado e o editor reportou conflito.

Na repetição com a correção, quatro casos em MongoDB real passaram. Os testes focados `ResultDocumentEditingTests`, `UuidCodecTests` e `ResultPanelTests` somaram 40 aprovações e zero falhas. A regressão aninhada também entrou na fixture explícita `ConsoleMongoIntegrationTests`. Registros locais `tmp/fase05-t01-mongo/bson-before.log` e `bson-after-expanded.log`. O aceite completo continua aberto para as combinações de autenticação e topologia restantes, a jornada nativa e o snapshot final.

### Conflito em coleção com collation padrão

Em 16/11/2026, a sonda no mesmo ambiente standalone criou uma coleção com collation `en` de força secundária. Outro cliente alterou `Original` para `original` após a leitura. Antes da correção, a edição e a exclusão da cópia anterior foram aceitas pelo servidor. A collation da coleção tratava os dois textos como equivalentes no filtro atômico. [Collation do MongoDB](https://www.mongodb.com/docs/manual/reference/collation/)

A releitura por identidade e a gravação a partir de snapshot passaram a usar `locale: "simple"`. A repetição mostrou conflito na edição e na exclusão, com o documento concorrente preservado. Com uma cópia atual, a edição e a exclusão concluíram. Uma substituição com filtro manual continuou encontrando o texto pela collation padrão da coleção.

O snapshot isolado `1810888` com as alterações da Fase 04 e as duas correções de conflito da F05-T02 passou nos seis casos da sonda em MongoDB real. Também passaram 59 testes unitários focados de resultados, edição, UUID e Explorer e 18 testes de integração de identificadores e UUID. A regressão ficou na fixture explícita `ConsoleMongoIntegrationTests`. Registros locais `tmp/fase05-t01-mongo/collation-before.log` e `collation-after.log`. A rodada preserva as pendências de homologação por ambiente e no snapshot final.

### Perfis SCRAM e troca de primário

Em 16/11/2026, a sonda `WorkspaceKeepsWriterAndReaderIsolatedAcrossAnActualPrimaryElection` passou no build Release `net10.0` do snapshot isolado `1810888` com os patches da Fase 04 e as correções da F05-T02. O processo de testes Windows x64 acessou MongoDB Community `8.0.34` x64 por três portas em loopback. O replica set descartável usou três processos no mesmo contêiner Podman do Ubuntu/WSL, com um primário e dois secundários. A imagem local tem ID `f3d94f806e2f45322eebb70046070b69c8fb4b88d443329e763add115ed87246`.

| Cenário | Esperado | Observado |
| --- | --- | --- |
| Salvar e reabrir dois perfis SCRAM-SHA-256 | `read` e `readWrite` mantêm referências de segredo distintas e URIs persistidas sem senha. | O repositório LiteDB reabriu os dois perfis com referências distintas e URIs sem senha. O adaptador de segredos da sonda era em memória. |
| Ler e tentar gravar com `read` | A consulta funciona e o servidor recusa a gravação. | A edição pelo `DocumentMutationViewModel` falhou e o documento manteve `Antes`. A tentativa de inserção pelo `WorkspaceService` retornou código MongoDB `13` (`Unauthorized`). |
| Eleição após rebaixar o primário | A próxima operação do perfil `readWrite` encontra o novo primário usando a mesma instância de `MongoClientPool`. | O primário mudou de `localhost:61327` para `localhost:61328`. O mesmo serviço inseriu `Depois` e o perfil `read` recuperou os dois documentos esperados. |

O roteiro e os registros sanitizados estão em `tmp/fase05-replica/Run-Replica.ps1`, `bootstrap.log` e `app-replica.log`. A troca foi induzida com `replSetStepDown`. A sonda exercitou o serviço e o view model, com desktop nativo, cofre do SO, hosts independentes e candidato final ainda sem prova nesta rodada. [Comando `replSetStepDown` no MongoDB 8.0](https://www.mongodb.com/docs/v8.0/reference/command/replsetstepdown/)

#### Queda abrupta do primário

Em 16/11/2026, o mesmo snapshot isolado passou em uma nova instância do replica set com `w=majority`. A sonda identificou pelo `hello` o primário em `localhost:56943`, confirmou o PID e a porta do `mongod` dentro do contêiner descartável e verificou o término por `SIGKILL`. Esperava-se que, com maioria disponível, a próxima gravação feita pelo mesmo `WorkspaceService` e `MongoClientPool` aguardasse a eleição e fosse confirmada dentro do prazo de 50 s. O novo primário foi `localhost:56944`, a gravação foi confirmada em 10,45 s e o perfil `read` recuperou os dois documentos esperados, gravados antes e depois da falha. O tempo é de uma observação local.

Registros locais `tmp/fase05-replica/crash-bootstrap.log` e `crash-app-replica.log`. A primeira tentativa parou no controle de PID da sonda, corrigido antes da repetição. Os três processos compartilharam o contêiner. Queda de host, perda de quórum, falha durante uma escrita em andamento e desktop nativo permanecem em aberto.

#### Troca e queda do primário no f05.15

Em 17/11/2026, a sonda com assemblies extraídos do ZIP Windows x64 f05.15 repetiu a troca por `replSetStepDown` e a queda do primário por `SIGKILL`, cada uma em um replica set novo de três processos MongoDB 8.0.34. Nos dois casos, os membros compartilharam um contêiner Podman no WSL 2, com portas em loopback, perfis SCRAM-SHA-256 e confirmação `w=majority`. Antes da troca, o perfil `read` consultou o documento e teve negadas a edição e a inserção. Após a troca, o mesmo `WorkspaceService` e o mesmo pool confirmaram a próxima inserção no novo primário. O perfil de leitura recuperou os dois documentos, gravados antes e depois da mudança.

A inserção seguinte foi confirmada em 0,02 s após o retorno do `replSetStepDown` e em 9,38 s após o retorno da sonda de `SIGKILL`. São tempos de duas observações locais. O SHA-256 das bibliotecas usadas pela sonda coincidiu com o do ZIP extraído. Registros `bootstrap.log`, `app-replica.log`, `crash-bootstrap.log`, `crash-app-replica.log` e `replica-proof-bundle-sha256.txt` em `tmp/fase05-candidate-f05.15/`. A prova cobre a próxima operação com maioria disponível, pelo serviço e pelo view model de edição. Hosts independentes e desktops nativos seguem pendentes.

### Consultas e manutenção com papéis reais

Em 16/11/2026, o snapshot isolado `1810888` com os patches das Fases 04 e 05 executou a jornada pelo `WorkspaceService` contra MongoDB Community 8.0.34 x64. O replica set descartável de três processos em Podman/WSL aceitou três perfis SCRAM-SHA-256 com papéis `read`, `readWrite` e `read` + `dbAdmin` no banco `f05fixture`.

| Cenário | Resultado observado |
| --- | --- |
| Consultar como `read` | Filtro, projeção, ordenação e duas páginas devolveram os valores esperados. A contagem filtrada foi 2 e o `distinct` retornou 1 e 3. A leitura de metadados listou os índices e identificou a view. |
| Criar coleção, índice e view | `read` recebeu `Unauthorized` (13); `readWrite` criou os três objetos. A listagem confirmou que a tentativa negada deixou apenas `_id_` antes da criação do índice pelo escritor. |
| Editar somente o pipeline da view | `readWrite` recebeu 13 por falta de privilégio de `collMod`. Com o papel de manutenção, o comando anterior recebeu `InvalidOptions` (72) por omitir `viewOn`. O comando corrigido envia o pipeline e a origem resolvida no servidor. A view atualizada devolveu o documento esperado e manteve a origem. |
| Configurar validação | A prévia foi obtida pelo perfil que confirmou cada tentativa. `readWrite` recebeu 13 e o validador ficou vazio. `read` + `dbAdmin` aplicou `$jsonSchema` com `strict` e `error`; a releitura confirmou a regra e uma inserção incompatível recebeu código 121 sem aumentar a contagem. |

O teste explícito `AuthenticatedMongoMetadataTests.WorkspaceEnforcesServerRolesForQueriesAndMetadata` usa as variáveis `KAPIBARA_F05_REPLICA_READER`, `KAPIBARA_F05_REPLICA_WRITER` e `KAPIBARA_F05_REPLICA_MAINTAINER` de um `f05lab` recém-criado, com três portas em loopback e banco sintético `f05fixture`. O roteiro local é `tmp/fase05-replica/Run-Replica.ps1 -Metadata`. A falha original e a repetição estão em `metadata-before.log` e `metadata-app-replica.log` na mesma pasta. A prova cobre o serviço no host Windows x64. Desktop nativo, outras topologias e o candidato final seguem abertos. [Requisitos do `collMod` no MongoDB 8.0](https://www.mongodb.com/docs/v8.0/reference/command/collmod/)

No snapshot Release f05.15, o mesmo teste passou com os três papéis reais em outro replica set MongoDB 8.0.34 descartável. A repetição confirmou as permissões de coleção, índice e view, a paginação com projeção e ordenação, a contagem, o `distinct` e a recusa de um documento incompatível pelo validador. Logs `metadata-bootstrap.log` e `metadata-app-replica.log` em `tmp/fase05-candidate-f05.15/mongo-metadata/`.

### Transferência e recuperação após interrupção

Em 16/11/2026, o checkout `1810888` com alterações locais das Fases 02, 04 e 05 executou seis fixtures em Debug/net10.0 no host Windows x64. O MongoDB Community 8.0.34 amd64 standalone rodou sem autenticação em um contêiner Podman/WSL descartável, com porta publicada em loopback. As seis fixtures passaram, com zero falhas e zero ignorados.

| Cenário | Esperado e observado |
| --- | --- |
| Prévia do pacote e colisão | A prévia leu o manifesto sintético e bloqueou a importação no namespace ocupado. |
| Upsert explícito | O documento correspondente foi substituído e o novo documento apareceu no destino sintético. |
| Reabertura do proprietário LiteDB | O recibo reapareceu após a reabertura. O reinício em um destino elegível funcionou pelo serviço e pelos comandos Desktop em Avalonia Headless. |
| Queda do processo de importação após `BulkWrite` | Os documentos sintéticos já gravados permaneceram no MongoDB. O recibo reaberto ficou em `Prepared`, com progresso local zero. O reinício em modo Rejeitar foi bloqueado com `target-not-empty`. |
| Queda do processo de exportação antes do manifesto | O pacote incompleto tinha o marcador próprio e um arquivo de coleção fechado. A próxima inicialização do exportador removeu esse pacote e preservou o pacote publicado e o diretório sem marcador. |

Registro local `tmp/fase05-t01-mongo/transfer-recovery-worktree.log`. Foram terminados subprocessos de teste depois de marcos explícitos da transferência. A validação gráfica e a repetição no candidato final continuam abertas.

Na mesma infraestrutura, a sonda `F05TransferFormatsProof` em Release usou a árvore isolada de `1810888` com os patches das Fases 04 e 05. Testou JSON em array com Extended JSON, NDJSON e CSV com mapeamento explícito. Para cada formato, a prévia amostrou um registro, a importação avulsa usou um banco vazio, e o pacote lógico foi exportado e importado em outro banco vazio. A comparação dos bytes BSON confirmou `ObjectId`, UUID padrão, `Int64` acima do limite exato de um `double`, data UTC, `Decimal128` e texto acentuado com vírgula no CSV. A prévia de cada pacote alterado recusou a divergência de SHA-256 antes de criar um banco de destino. Ao final, não havia recibos pendentes.

Na primeira tentativa, reutilizar um banco para a segunda importação avulsa foi recusado pelo requisito de destino vazio. A repetição usou um banco por formato e as três jornadas passaram em uma sonda. Registros locais `tmp/fase05-t01-mongo/transfer-formats-occupied-target.log` e `transfer-formats-candidate.log`. A prova exercitou serviços e arquivos reais. Os diálogos do desktop e o candidato final permanecem pendentes.

#### Recuperação após queda na janela Windows x64 f05.11

A importação de um array Extended JSON foi exercitada em duas janelas Win32 de uma sonda com os dez assemblies conferidos do [ZIP Windows x64 f05.11](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0511). O ambiente usou Windows build 26300, MongoDB Community 8.0.34 em loopback e um workspace LiteDB sintético. Um interceptador da sonda encerrou o primeiro processo logo após o `BulkWrite` confirmar três gravações e antes de persistir os contadores do recibo. O processo terminou com código `-1`.

A segunda janela reabriu o mesmo LiteDB e carregou o recibo `Prepared`, com zero documentos contabilizados de três. A releitura no MongoDB confirmou os três documentos pelos bytes BSON, incluindo os valores `Int64` acima de 2⁵³. Ao selecionar o recibo e acionar **Verificar reinício**, a janela exibiu **O destino não está vazio** e desabilitou **Recomeçar do zero**. A recusa preservou o recibo. A sonda confirmou que a única coleção era sintética, removeu-a explicitamente e solicitou nova prévia e verificação. O reinício regravou os três documentos byte a byte. **Carregar checkpoints pendentes** mostrou que a lista estava vazia. A segunda execução terminou com código zero.

Os registros `environment.txt`, `first-process.log`, `reopened-process.log` e os PNGs em `tmp/fase05-candidate-f05.11/windows-import-crash-3c11de2c/` documentam os controles de recusa, autorização e conclusão. A primeira tentativa da sonda entrou no painel antes de o layout criar os controles. A repetição aguardou o layout antes de iniciar a importação. A prova cobre array JSON em janela nativa com assemblies do candidato, processo interrompido por uma sonda e reabertura do workspace sintético. Seguem abertas as provas no executável distribuído em perfil descartável e nas demais combinações nativas.

#### Recibo concluído sai da lista no Windows x64 f05.12

O PNG de conclusão do f05.11 mostrou que o recibo selecionado, a ação **Recomeçar do zero** e o texto da confirmação permaneciam até a recarga manual. O f05.12 remove do painel o recibo encerrado no LiteDB após a conclusão da importação avulsa ou do pacote lógico. Os demais recibos permanecem disponíveis. A operação normal volta a exigir confirmação e uma carga iniciada antes da conclusão não pode recolocar o recibo na lista.

Em 17/11/2026, a sonda repetiu a importação avulsa em janelas Win32 com os assemblies do ZIP Windows x64 f05.12, MongoDB Community 8.0.34 standalone em loopback e workspace LiteDB sintético. O primeiro processo terminou com código `-1` após o `BulkWrite`. O segundo encontrou o recibo `Prepared` com contadores zerados e três documentos gravados no MongoDB. O destino ocupado bloqueou o reinício. Após remoção explícita da coleção sintética e nova verificação, o reinício regravou os três documentos byte a byte. Antes de qualquer recarga, o painel exibiu a lista vazia, a confirmação em branco e o resultado com três documentos importados. O segundo processo terminou com código zero.

Foram aprovados 15 testes unitários da área, incluindo a recarga concorrente com outro recibo ainda pendente, e três integrações com MongoDB real. Os logs e os PNGs `blocked-restart.png` e `completed-receipts.png` estão em `tmp/fase05-candidate-f05.12/windows-import-crash-73c4530f/`. A sonda invocou os controles programaticamente na janela nativa. A prova no executável distribuído em perfil descartável e nas demais combinações nativas permanece aberta. [Snapshot e testes](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0512)

#### Recuperação da importação avulsa no Linux f05.12

Em 17/11/2026, os ensaios Linux x64 e ARM64 usaram os assemblies e bibliotecas gráficas extraídos dos respectivos tarballs auditados do f05.12. Em Ubuntu 24.04.5 com Podman, WSL 2 e Xvfb, janelas X11 exercitaram o painel com workspaces LiteDB sintéticos. A rodada ARM64 usou QEMU. O MongoDB Community 8.0.34 standalone ficou em loopback compartilhado pelo cliente e servidor, sem porta publicada.

O primeiro processo terminou com código 137 após o `BulkWrite` e antes da atualização do recibo. A janela reaberta encontrou o recibo `Prepared` em 0 de 3 documentos e conferiu os três BSON já gravados. A verificação recusou o destino ocupado e manteve o recibo. A sonda removeu explicitamente a única coleção sintética após verificar seu nome e recomeçou do zero. A releitura confirmou igualdade byte a byte, a lista exibiu zero pendências sem recarga manual e a confirmação anterior ficou vazia. O `mongosh` verificou de forma independente os três identificadores e os `Int64` acima de 2⁵³.

Os diretórios `linux-import-crash-x64-45e8d738/` e `linux-import-crash-arm64-a5f57a00/` em `tmp/fase05-candidate-f05.12/` guardam os logs, o Extended JSON canônico e os PNGs da recusa e da conclusão. Foram inspecionadas as capturas de recusa e conclusão no x64 e de conclusão no ARM64. As duas releituras independentes produziram o mesmo SHA-256 `b9fb274f13b5b0952be9522eda7a5995f08df33e0c98f5449f24f37752ec025a`. Os controles foram invocados pela sonda em X11. A homologação em desktop Linux nativo permanece aberta.

#### Reabertura pelo executável portátil Linux f05.12

No Linux x64, a sonda induziu a queda no mesmo ponto e o executável extraído do tarball auditado abriu o workspace interrompido. O ensaio confirmou o SHA-256 do ELF em execução pelo `/proc`. Pela árvore AT-SPI e por eventos X11, abriu a conexão, refez a prévia, selecionou o recibo `Prepared` e verificou a recusa em destino ocupado. Após remoção explícita da coleção sintética, nova verificação liberou o reinício. O Studio mostrou três documentos importados, removeu o recibo sem nova carga da lista e deixou a confirmação em branco. As releituras independentes do MongoDB antes da limpeza e depois do reinício foram idênticas.

A primeira preparação do contêiner não incluía `gdbus`. A rodada seguinte chegou à elegibilidade, mas a sonda esperava um rótulo em outro idioma. A repetição com o rótulo pt-BR observado terminou com código zero. `tmp/fase05-candidate-f05.12/linux-import-executable-x64-943cd927/` guarda as capturas X11 inspecionadas, `run.log` e os dois arquivos de releitura.

O executável ARM64 repetiu a jornada sob QEMU. A primeira sonda tentou identificar o executável direto por `/proc/<pid>/exe` e parou antes de interagir com a janela. Na repetição, `/proc/<pid>/maps` confirmou o ELF ARM64 auditado no processo emulado. A recusa, a verificação em destino vazio, o reinício e a retirada imediata do recibo passaram. As releituras antes e depois do reinício tiveram o mesmo hash que no x64. `tmp/fase05-candidate-f05.12/linux-import-executable-arm64-4897e880/` guarda o log com código zero e o PNG de conclusão inspecionado. A execução em desktop Linux nativo continua pendente.

#### Recuperação de pacote lógico com definições no f05.12

Em 17/11/2026, a sonda exportou um banco sintético de MongoDB Community 8.0.34 com três documentos, valores `Int64` acima de 2⁵³, UUID BSON subtipo 04, índice `qty_1`, view com projeção e validador de tipo. Uma janela com os assemblies do candidato abriu a prévia do pacote e a revisão das definições e iniciou a importação em outro banco vazio. O primeiro processo foi terminado após o `BulkWrite` e antes da gravação dos contadores do recibo.

Na reabertura, o recibo do pacote estava em `Prepared` com 0 de 3 documentos contabilizados e o MongoDB conservava os três BSON gravados. O destino ocupado bloqueou o reinício. Após a remoção explícita da única coleção sintética confirmada, a sonda desativou a restauração de definições. A verificação recusou a mudança de plano e preservou o recibo e o banco vazio. Com a opção original, nova prévia e verificação, o reinício restaurou os documentos byte a byte, o índice, a projeção da view e o validador. O MongoDB recusou o tipo inválido com código 121. O banco de origem conservou os mesmos documentos. O recibo e a confirmação sumiram do painel sem recarga e o LiteDB ficou sem recibos pendentes.

No Windows x64 build 26300, as janelas Win32 usaram os assemblies do ZIP auditado e o segundo processo terminou com código zero. `tmp/fase05-candidate-f05.12/logical-crash-win-x64-36ed62da/` contém os logs e o PNG de conclusão inspecionado. A sonda criou os bancos descartáveis e invocou os controles programaticamente.

As duas rodadas Linux repetiram a prova com assemblies e bibliotecas gráficas dos tarballs auditados em Ubuntu 24.04.5, Podman no WSL 2 e Xvfb, com QEMU no ARM64. Os processos de queda terminaram com código 137 e as reaberturas com código zero. O `mongosh` verificou de forma independente os documentos, o UUID, a chave do índice, a projeção da view e a definição do validador. O Extended JSON canônico teve SHA-256 `be0cfa34dd72b7e81e6d7cfdede98976175a21d94014da317a797610e97d3887` nos dois RIDs. Logs e PNGs em `logical-crash-linux-x64-8d3bcff2/` e `logical-crash-linux-arm64-d19ecbe0/` dentro de `tmp/fase05-candidate-f05.12/`. A execução gráfica dos portáteis em desktops nativos permanece pendente.

#### Reinício de pacote lógico no Windows x64 f05.15

Em 17/11/2026, com os assemblies do ZIP f05.15 no Windows build 26300 e MongoDB 8.0.34 descartável, a sonda encerrou o processo após `BulkWrite` e antes de atualizar o recibo. A reabertura mostrou `Prepared` com 0 de 3 documentos contabilizados. Uma consulta independente confirmou os três documentos gravados. A verificação bloqueou o reinício com destino ocupado e, após o esvaziamento explícito da fixture, recusou a mudança da opção de restaurar definições, preservando o recibo e o destino vazio.

Com o plano original e nova confirmação, o segundo processo restaurou o BSON byte a byte, o índice secundário, a projeção da view e o validador. O recibo saiu do painel sem recarga manual. A primeira saída foi `-1`, conforme a interrupção induzida, e a segunda foi zero. Logs e PNGs inspecionados em `tmp/fase05-candidate-f05.15/logical-crash-win-x64-a692437b/`. A prova Win32 usou os assemblies extraídos e um workspace sintético explícito. A reabertura pelo executável em perfil Windows descartável permanece pendente.

## Consulta e edição via mongos

Em 17/11/2026, `ShardedMongoWorkspaceTests.WorkspaceRoutesReadsAndGuardedWritesThroughMongos` passou em Debug no Windows x64, na árvore de `1810888` com os patches locais das Fases 04 e 05. O teste usou `WorkspaceService`, o driver do Studio e um proprietário LiteDB sintético. O MongoDB Community 8.0.34 x64 rodou sem autenticação em contêiner descartável Podman/WSL, com uma porta publicada em loopback para o `mongos` e três replica sets de um membro internos ao contêiner.

| Cenário | Esperado e observado |
| --- | --- |
| Topologia e índice | O Studio identificou `Mongos / Sharded`, sem nome de replica set e sem instância selecionável. Encontrou o índice `tenant_1`. |
| Consulta entre shards | A coleção tinha um documento em cada shard. Ordenação por `tenant`, limite 1 e `skip` retornaram primeiro o tenant `-1` e depois o tenant `1`. A projeção omitiu o marcador da massa. Os valores BSON `Int64` acima de 2⁵³ chegaram intactos. A contagem retornou 2. |
| Gravação protegida | A substituição com filtro contendo `_id`, chave de shard e valores originais modificou um documento. Repetir com o filtro anterior encontrou zero documentos. A releitura confirmou todo o BSON atualizado. |

O roteiro `tmp/fase05-sharded/Run-Sharded.ps1` prepara e remove o contêiner, aponta `KAPIBARA_F05_SHARDED_URI` para o loopback e executa o teste explícito com `dotnet test --no-build --no-restore --filter FullyQualifiedName~ShardedMongoWorkspaceTests` no projeto IntegrationTests. `bootstrap.log` confirma a topologia e a distribuição e `app-sharded.log` registra 1 teste aprovado. A base foi a imagem local `mongodb/mongodb-atlas-local:8.0` de ID `f3d94f806e2f`. O SHA-256 publicado do arquivo oficial `mongodb-linux-x86_64-rhel93-8.0.34.tgz` foi conferido. O hash do executável `mongos` extraído foi `0c32f9d6411b9e9c982f4879d742a7be5cf640b4471e4c2053dcfe128287c144`, registrado em `mongos-rhel-download.log`. [Implantação de cluster fragmentado em MongoDB 8.0](https://www.mongodb.com/docs/v8.0/tutorial/deploy-shard-cluster/) · [Comando moveChunk](https://www.mongodb.com/docs/v8.0/reference/command/movechunk/)

A cobertura é do serviço com dois shards em um único host. Atlas hospedado, hosts separados, desktop gráfico e repetição no candidato final seguem sem evidência nesta combinação.

### Permissões SCRAM via mongos

Ainda em 17/11/2026, na árvore Debug de `1810888` com os patches locais, `Run-Sharded.ps1 -Scram` criou outro contêiner da mesma imagem. Os quatro processos usaram um keyfile efêmero e as contas sintéticas foram limitadas a SCRAM-SHA-256. O mesmo caso de topologia, índice, paginação, projeção e contagem passou com o perfil `read` no serviço Windows x64. [Controle de acesso por keyfile em cluster fragmentado no MongoDB 8.0](https://www.mongodb.com/docs/v8.0/tutorial/deploy-sharded-cluster-with-keyfile-access-control/)

| Cenário | Esperado e observado |
| --- | --- |
| Consulta anônima | O servidor recusou a consulta pelo `mongos` com código 13 (`Unauthorized`). |
| Edição com papel `read` | O servidor recusou a substituição com código 13. O filtro original continuou encontrando um documento, confirmando que o estado anterior foi preservado. |
| Edição com papel `readWrite` | A substituição modificou um documento. A repetição com o filtro anterior encontrou zero. O perfil `read` releu o documento com o estado editado e o mesmo BSON `Int64`. |

`ShardedMongoWorkspaceTests.WorkspaceEnforcesScramRolesThroughMongos` passou com 1 teste aprovado. `tmp/fase05-sharded/bootstrap-scram.log` confirma o keyfile e um documento em cada shard. `app-sharded-scram.log` registra os dois códigos 13 e o resultado do teste. As credenciais da massa foram repassadas por variáveis de ambiente do subprocesso e descartadas com o contêiner. A rodada exercitou a autorização do servidor pela camada de aplicação. O cofre do sistema operacional segue fora do alcance dessa prova.

#### Dois shards no snapshot f05.15

Em 17/11/2026, os dois testes explícitos do snapshot Release f05.15 passaram no Windows x64 contra dois clusters MongoDB 8.0.34 descartáveis, um sem autenticação e um com SCRAM-SHA-256. Cada cluster confirmou um documento em cada shard antes do teste. O serviço reconheceu `Mongos / Sharded`, encontrou o índice e devolveu duas páginas projetadas, a contagem correta e os valores BSON `Int64` esperados. Com SCRAM, o `mongos` negou a consulta anônima e a substituição com `read` pelo código 13. A substituição protegida com `readWrite` alterou um documento, e repetir com o filtro anterior encontrou zero. O perfil de leitura releu exatamente o BSON pretendido.

A primeira tentativa encontrou o caminho temporário do `mongos` ausente. O binário foi reposto pelo arquivo oficial e conferido contra o checksum publicado e o SHA-256 do binário usado no ensaio anterior. Logs, hash do assembly de testes e verificação do binário em `tmp/fase05-candidate-f05.15/sharded/`. Os processos dos shards e do roteador compartilharam o mesmo host de laboratório. Desktop nativo, hosts independentes e Atlas hospedado seguem pendentes.

## Consulta, edição e exportação no Windows nativo

Em 17/11/2026, no Windows x64 build 26300, o host gráfico de teste abriu a `MainWindow` do checkout Debug `1810888` com os patches locais. O host preparou um perfil de conexão em um proprietário LiteDB sintético novo. O MongoDB Community 8.0.34 x64 rodou em standalone sem autenticação, com dados sintéticos em contêiner Podman/WSL e publicação apenas em loopback.

| Cenário | Esperado e observado |
| --- | --- |
| Conectar e navegar | Expandir o perfil conectou ao servidor. Abrir `f05gui › orders` criou a aba com destino fixo e deixou os resultados vazios até clicar em **Executar**. |
| Consultar e editar | A consulta do Console trouxe dois documentos. Em **Documentos → Editar…**, a edição mudou apenas o estado do `_id:1`. A confirmação identificou o banco, a coleção e o `_id`. Após a gravação, executar novamente trouxe o estado editado e manteve o documento de controle. |
| Exportar | **Exportar página…** abriu o seletor nativo do Windows. O formato Extended JSON gravou `resultados.json` em um novo destino e o rodapé informou dois documentos exportados. |
| Conferir a persistência e o arquivo | Depois de fechar a janela, uma leitura independente via mongosh confirmou os dois documentos. O Extended JSON do arquivo e o da releitura coincidiram após decodificar o JSON. Foram preservados os valores `Int64` acima de 2⁵³ e os bytes dos dois UUIDs BSON de subtipo `04`. |

Roteiro local `tmp/fase05-desktop/Run-GuiMongo.ps1`. Em `tmp/fase05-desktop/mongo-58791032/`, `resultados.json` tem SHA-256 `002D3961F55AF6937ED6EDBCC3CF0970CE4352FCA75B69C827F41E8D53D46519`. `mongo-readback.json` contém a leitura independente e `comparacao.json` registra a equivalência, os IDs e ambos os hashes. A janela de teste fechou e o contêiner descartável foi removido.

A prova cobre a janela Windows x64 com perfil pré-cadastrado em dados sintéticos, a gravação explícita no servidor e o seletor nativo de Extended JSON. Uma [rodada gráfica posterior](task-04-acessibilidade-e-desktop.md#clipboard-e-seletor-csv-no-windows-nativo) confirmou exportação CSV, cópia do documento e a releitura integral por `_id` após uma projeção parcial. O cadastro gráfico de conexão, importação gráfica e repetição com autenticação, outras topologias, Linux nativo e o candidato final seguem em aberto nesta jornada.

### Persistência de credenciais no Windows

Em 17/11/2026, no checkout Debug de `1810888` com alterações locais, dois ensaios passaram no Windows x64 build 26300. `WindowsCredentialManagerProtectsProfileEndToEndAndDeletionRemovesTarget` salvou um perfil sintético pelo proprietário LiteDB com o Credential Manager real. Resolveu a URI pelo cofre, verificou a ausência da senha na inspeção das coleções e nos bytes do arquivo e confirmou que excluir o perfil removeu a entrada do cofre. O diário local de recuperação ficou vazio. `WindowsCredentialManagerRoundTripUsesUniqueTargetAndCleansItInFinally` confirmou gravação, leitura e remoção usando uma referência aleatória exclusiva.

Cada caso passou em execução nominal com `dotnet test` no projeto IntegrationTests, com `--no-build --no-restore` e filtro pelo nome do método. Registros em `tmp/fase05-full-suite/windows-credential-manager.log` e `windows-credential-roundtrip.log`. Os ensaios usaram apenas segredos sintéticos e não abriram conexão MongoDB. A autenticação via perfil persistido no desktop e o cofre Linux permanecem em aberto.

## MongoDB com os assemblies do candidato 0.14.0-f05.3

Em 17/11/2026, o harness Release do [candidato local](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f053) rodou no Windows x64 build 26300. A preparação conferiu o SHA-256 `753a57d3c276e526eda4f2d106fef53dbde1f43d0b5a12f6c9f61ea798a3c317` do ZIP e carregou as DLLs do Studio, `MongoDB.Driver` e `MongoDB.Bson` extraídas do single-file. Os hashes da cópia conferem com os extraídos. O harness foi executado com `dotnet vstest` e filtros por fixture ou cenário.

| Ambiente | Esperado e observado | Evidência |
| --- | --- | --- |
| MongoDB Community 8.0.34 x64 standalone em Podman/WSL | Sete testes passaram. A prévia barrou colisão de namespace. Importações elegíveis retomaram após reabrir o proprietário LiteDB. A interrupção após `BulkWrite` deixou um recibo `Prepared` e bloqueou o reinício sobre destino ocupado. A recuperação de exportação removeu somente a pasta incompleta da fixture. Upsert e materialização da view atingiram o destino esperado. | `mongo-standalone.log` |
| Replica set de três membros com SCRAM-SHA-256 em Podman/WSL | Um primário e dois secundários subiram. A sonda verificou paginação, projeção, ordenação, contagem e distinct. O servidor negou as alterações fora do papel concedido e rejeitou o documento que violava o validator. | `metadata-bootstrap.log`, `metadata-app-replica.log` |
| Dois shards via `mongos` com SCRAM-SHA-256 em Podman/WSL | A sonda confirmou um documento por shard, preservou `Int64` na paginação e constatou código 13 para consulta anônima e edição com papel `read`. Com `readWrite`, a edição passou e a repetição com o filtro anterior encontrou zero documentos. | `bootstrap-scram.log`, `app-sharded-scram.log` |
| `mongod.exe` 8.0.34 portátil no Windows x64 | Doze testes da fixture explícita do Console passaram. Cobriram duas páginas de 100 em 5.000 documentos, conflito após alteração de tipo BSON em array, conflito sob collation, exportação da página, cancelamento e Console com dois processos locais. Os ensaios históricos do adaptador de escrita chamaram-no diretamente com massa sintética. | `mongo-windows-console.log` |
| Composição de agentes | Oito testes separados passaram com as mesmas DLLs. A composição padrão recusou aprovação sem autorizador e manteve o catálogo do broker somente leitura, sem registrar escrita nem consultas diretas a documentos. | `mongo-agent-composition.log` |

Os registros ficam em `tmp/fase05-candidate-f05.3/`. `mongo-bundle.log` inventaria os hashes das DLLs e `mongo-tests.path` aponta o harness. O arquivo oficial `mongodb-windows-x86_64-8.0.34.zip` coincidiu com o SHA-256 publicado `6b021a0864494e4decf278b36477a29eb36072432773e4e62c2f42c302630db0`. O executável do ZIP reportou `NotSigned` na consulta de Authenticode. `mongo-windows-source.json` registra a procedência e o hash do executável. A fixture iniciou processos em loopback com diretórios descartáveis e verificou sua remoção ao encerrar. Os contêineres da rodada também foram removidos. [Procedimento do ZIP oficial para Windows](https://www.mongodb.com/docs/v8.0/tutorial/install-mongodb-on-windows-zip/)

Um segundo recorte com o mesmo ZIP passou em sete casos de `F05LiveBsonProof` e `F05TransferFormatsProof`. No standalone descartável, foram confirmados BSON/UUID, bloqueio de edição direta da cópia parcial, conflitos por tipo BSON e collation, exportação limitada à página carregada e importação JSON, NDJSON e CSV com mapeamento. Cada formato preservou os bytes BSON pelo pacote lógico. Um pacote adulterado foi recusado pela divergência de SHA-256 antes de criar o destino. Registro `tmp/fase05-candidate-f05.3/live-bson-formats.log`.

A execução cobre os assemblies empacotados e os servidores descritos. A reabertura gráfica do single-file em perfil descartável, a jornada gráfica com perfil autenticado, Atlas hospedado e as demais combinações nativas seguem abertas.

### TLS com os assemblies do tarball Linux x64

Em 17/11/2026, no Ubuntu x64 sob WSL 2 com .NET 10.0.15, a sonda Release usou `MongoWorkspaceService` e o driver extraídos do tarball `0.14.0-f05.3`. O SHA-256 do tarball foi conferido como `dfc4235686c2ecdf2569958f124957907b37999721a04b71a09da27e48aca1d2`. Os hashes das DLLs usadas pela sonda coincidiram com os extraídos do ELF. O MongoDB Community 8.0.34 standalone em Podman publicou a porta apenas no loopback e exigiu TLS. O certificado de servidor tinha SAN `DNS:localhost` e foi assinado pela CA efêmera da fixture. A confiança foi configurada no ambiente dos subprocessos de teste, sem alteração do repositório de certificados do sistema. [Configuração TLS do MongoDB 8.0](https://www.mongodb.com/docs/v8.0/tutorial/configure-ssl/)

| Conexão na mesma porta | Esperado e observado |
| --- | --- |
| `localhost`, `tls=true`, CA da fixture | A consulta projetada retornou o documento sintético com `Int64` `9007199254740993`. |
| `127.0.0.1`, `tls=true`, CA da fixture | A consulta foi recusada com `RemoteCertificateNameMismatch`. |
| `localhost`, `tls=true`, CA ausente | A consulta foi recusada com `UntrustedRoot`. |
| `localhost`, `tls=false` | A consulta foi recusada com `MongoConnectionException`. |

Registros em `tmp/fase05-candidate-f05.3/`, com `tls-proof.log`, `tls-proof-build.log`, `tls-proof-bundle.log` e `tls-proof-dll-hashes.log`. O primeiro bootstrap falhou por falta de acesso do UID padrão do contêiner ao PEM (`tls-proof-initial.log`). A repetição usou UID 0 dentro do contêiner rootless, mantendo a chave efêmera com acesso restrito. A primeira checagem da cadeia esperava um rótulo genérico e recebeu `UntrustedRoot` do runtime (`tls-proof-chain-diagnostic.log`). Com a asserção ajustada ao diagnóstico, as quatro conexões produziram os resultados da tabela. A fixture removeu o contêiner e as chaves temporárias. Essa prova cobre identidade e confiança do servidor. mTLS, Atlas hospedado e execução nativa em desktop seguem em aberto.

### Descoberta SRV e TXT no Linux x64

Em 17/11/2026, um harness Release autocontido em .NET 10.0.13 usou as DLLs do tarball Linux x64 `0.14.0-f05.3`, com os mesmos hashes da prova TLS. Em Podman sob Ubuntu WSL 2, o MongoDB Community 8.0.34 standalone exigiu TLS e autenticou uma conta efêmera `read` via SCRAM-SHA-256. A rede Podman interna ficou sem rota IPv4 padrão e sem portas publicadas. Um servidor DNS da fixture respondeu SRV, TXT e A no contêiner. O `resolv.conf` de teste existiu apenas no contêiner. [Formato de conexão SRV](https://www.mongodb.com/docs/manual/reference/connection-string-formats/#srv-connection-format) · [Especificação MongoDB de descoberta DNS](https://github.com/mongodb/specifications/blob/master/source/initial-dns-seedlist-discovery/initial-dns-seedlist-discovery.md)

| Cenário | Esperado e observado |
| --- | --- |
| `mongodb+srv` com TXT `authSource=f05auth` | O driver consultou SRV e TXT, resolveu `mongo.f05.test` e leu o `Int64` sintético. A URI omitiu `tls` e `authSource`. O sucesso exigiu o TLS do servidor, a CA da fixture e a conta cadastrada apenas em `f05auth`. |
| `authSource=f05srv` explícito na URI | O parâmetro da URI prevaleceu sobre o TXT. O servidor recusou a autenticação com `MongoAuthenticationException`. |
| SRV aponta para `mongo.other.test` | A consulta SRV recebeu o registro. O driver terminou a seleção com zero servidores elegíveis e o log DNS não teve consulta A/AAAA ao alvo. A fixture dispunha de um registro A e um certificado correspondente para detectar uma conexão indevida. |

A configuração inicial com a rede Podman `none` e DNS loopback não encontrou um servidor DNS configurado no driver. A repetição usou a interface da rede interna para o DNS. O diagnóstico para o alvo fora do domínio apareceu como timeout de seleção com `Servers : []`. A sonda final conferiu esse estado e as consultas DNS. Registros `tmp/fase05-candidate-f05.3/srv-proof.log`, `srv-proof-loopback-dns.log`, `srv-proof-outside-diagnostic.log` e `srv-proof-dll-hashes.log`. O contêiner, a rede e as chaves foram removidos. A prova cobre a descoberta inicial com DNS controlado. Atlas hospedado, redistribuição de membros SRV e desktop Linux nativo permanecem abertos.

#### TLS e descoberta SRV no f05.15

Em 17/11/2026, duas sondas usaram `MongoWorkspaceService`, o driver e `DnsClient` extraídos do tarball Linux x64 f05.15, com hashes conferidos e versão verificada em execução. O MongoDB 8.0.34 exigiu TLS nos dois ensaios. A CA efêmera foi configurada só para os subprocessos. Em loopback, o host `localhost` com CA confiável retornou o `Int64` `9007199254740993`. As outras conexões foram recusadas por `RemoteCertificateNameMismatch`, `UntrustedRoot` e `MongoConnectionException` quando o cliente tentou sem TLS.

Em uma rede interna Podman sem porta publicada, a URI `mongodb+srv` descobriu o host e leu `authSource` pelo registro TXT. A consulta retornou o `Int64` via TLS e SCRAM-SHA-256. Um `authSource` incorreto explícito prevaleceu sobre o TXT e a autenticação falhou. Para um alvo fora do domínio, o driver registrou zero servidores elegíveis. O DNS da fixture confirmou a resposta SRV e a ausência de consultas A/AAAA para esse alvo.

As duas sondas terminaram com código zero em WSL 2. Os registros `tls-proof.log`, `srv-proof.log` e `mongo-connection-sha256.txt` estão em `tmp/fase05-candidate-f05.15/`. A cobertura é da camada de serviço, com MongoDB standalone e DNS controlado. Atlas hospedado, redistribuição de membros SRV, mTLS e desktop nativo continuam em aberto.

### Importação avulsa na janela Ferramentas do Windows

Em 17/11/2026, um harness Release abriu a janela nativa **Ferramentas** no Windows x64 build 26300. As DLLs do Studio e do driver corresponderam às extraídas do ZIP `0.14.0-f05.3`, de SHA-256 `753A57D3C276E526EDA4F2D106FEF53DBDE1F43D0B5A12F6C9F61EA798A3C317`. O workspace LiteDB era sintético. O MongoDB Community 8.0.34 standalone executou em Podman/WSL com a porta publicada apenas em loopback.

A sonda preencheu o formulário de importação avulsa com três arquivos reais, um banco vazio por formato e a coleção `records`. Para JSON em array, NDJSON e CSV, a prévia mostrou o destino e os campos sem criar coleção. Digitar outro nome de banco manteve a importação indisponível. Alterar a coleção depois de confirmar limpou a prévia e a confirmação. Cada gravação exigiu nova prévia, o nome exato do banco e a ação explícita no botão. No CSV, a prévia também recusou o mapeamento JSON inválido.

Uma leitura independente encontrou um documento em cada destino. Os bytes BSON coincidiram com o documento esperado, incluindo `ObjectId`, UUID padrão, `Int64` `9007199254740993`, `Decimal128` `123.45` e o texto `Ação, azul`. Nenhuma importação concluída deixou recibo pendente. A sonda acionou os botões por peers de automação e informou os caminhos pelos campos do formulário.

As duas rodadas passaram e removeram seus contêineres. Em `tmp/fase05-candidate-f05.3/`, `Run-MongoGuiImport.ps1` recria a fixture, `mongo-gui-import-proof.cs` contém as asserções e `mongo-gui-import.log` guarda o resultado final. As capturas de 1.650×1.110 foram inspecionadas. `mongo-gui-import-preview.png` tem SHA-256 `B3268BCFE0212511E2A01BC9F98F2FD941C42C27786A2DDCE1860C37348D8C7B`. `mongo-gui-import-result.png` tem SHA-256 `2FEB3D33BC5CB694EEC1C8F5BAD2C3CED4735405746D2ED84741CF3674B52C15` e mostra **1 documento(s) importado(s) em records**.

#### Seletor nativo de arquivo para importação avulsa

Em 17/11/2026, em Windows x64 build 26300, a sonda repetiu os três formatos com as bibliotecas do ZIP `0.14.0-f05.5`, SHA-256 `17B0D0E5BC407229C30C377192AED8039B1BB9F976FE23DEF5C384EE833A9620`. O workspace isolado usou MongoDB Community 8.0.34 descartável, publicado apenas em loopback a partir de Podman/WSL.

Para JSON em array, NDJSON e CSV, **Escolher arquivo** abriu um diálogo Win32 `#32770` pertencente à janela **Ferramentas**, com título em pt-BR. O controlador escreveu o caminho absoluto do arquivo sintético no campo nativo, confirmou a seleção e verificou o retorno à proprietária com o caminho Unicode preservado. A escolha e a prévia deixaram o destino sem coleções. Reabrir o seletor e cancelar preservou o caminho, a prévia e a confirmação. A troca de coleção invalidou a prévia e exigiu nova confirmação antes de gravar.

Cada destino recebeu um documento byte a byte idêntico à referência BSON, incluindo UUID padrão, `Int64`, `Decimal128` e texto acentuado. O CSV usou o mapeamento explícito e recusou primeiro o mapeamento inválido. Nenhuma importação deixou recibo pendente. A rodada concluiu com código zero e removeu o contêiner.

Em `tmp/fase05-candidate-f05.5/`, `mongo-gui-file-picker.log` guarda as seis aberturas do diálogo e os resultados. `mongo-gui-file-picker-proof.cs`, `Operate-ImportFilePicker.ps1` e `Run-MongoGuiFilePicker.ps1` guardam a sonda e o roteiro. Foram inspecionadas as capturas da janela de 1.650×1.110, `file-picker-preview.png` com SHA-256 `6438D679D253760CC4CB491562A8C844CD445BB0DEF2242EDBD4C90E6CB96182` e `file-picker-result.png` com SHA-256 `E95F9FBD147FC4D3CF42E9608D56A2B05796438F086495194B19A696198A21E1`. A sonda selecionou pelo campo de caminho do diálogo e abriu a janela a partir das bibliotecas do ZIP. A execução pelo binário distribuído em perfil Windows descartável e a jornada em desktop Linux nativo seguem pendentes.

### Pacote lógico e restauração de definições no Windows

Em 17/11/2026, a janela nativa **Ferramentas** no Windows x64 build 26300 exportou um pacote de um MongoDB Community 8.0.34 descartável em Podman/WSL, acessível apenas por loopback. Na primeira rodada, as DLLs vieram do ZIP `0.14.0-f05.3` com o SHA-256 da rodada de importação avulsa. O manifesto exportado gravou a chave do índice obrigatório `_id_` como `{ "_id" : { "$numberInt" : "1" } }`. Esperava-se que a prévia marcasse o índice como idêntico ao que o MongoDB cria no destino. Ela bloqueou a restauração porque reconhecia apenas um número JSON simples. A regressão automatizada reproduziu o bloqueio para Extended JSON canônico.

A prévia passou a interpretar a chave e as opções como BSON e a usar a mesma regra da restauração. A prova automatizada cobre JSON simples, Extended JSON canônico, direção incompatível e opção incompatível. O recorte de regressão passou em 24 testes, com zero falhas e zero ignorados. Para repetir a jornada, a sonda substituiu apenas a DLL de Infraestrutura por uma build Release local, com SHA-256 `FC29324AB32B291068BC7F15EA85AB5CC6A449ABBE55614D44D37116D81D1454`.

| Cenário | Resultado observado |
| --- | --- |
| Exportar pela janela | Criou o manifesto e os arquivos do pacote sem marcador de exportação incompleta. |
| Alterar um byte da cópia após a prévia | A confirmação foi seguida de recusa por divergência de SHA-256. Uma leitura independente confirmou que o destino continuou vazio. |
| Importar o original com restauração de definições | A prévia mostrou `_id_` como idêntico e omitido. A restauração explícita recuperou o índice `qty_1`, o validador e a view `visible_records`, sem falhas nem bloqueios. |
| Relê-lo pelo driver | Os bytes BSON coincidiram, incluindo UUID padrão, `Int64`, `Decimal128` e Unicode. A view devolveu a projeção esperada e o validador recusou a gravação com tipo inadequado, código 121. Nenhum recibo de importação ficou pendente. |

Em `tmp/fase05-candidate-f05.3/`, `mongo-gui-package-before.log` e `mongo-gui-package-unit-before.log` registram a falha anterior. `mongo-gui-package-unit-after.log`, `mongo-gui-package-fix-build.log` e `mongo-gui-package.log` registram a correção. Foram inspecionadas as capturas `mongo-gui-package-export.png`, `mongo-gui-package-tampered.png` e `mongo-gui-package-restored.png`, com hashes em `mongo-gui-package-png-hashes.log`. A sonda usou os botões da janela via peers de automação e preencheu os caminhos pelos campos.

A repetição com o [candidato local 0.14.0-f05.4](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f054) passou nos mesmos cenários. A sonda extraiu as DLLs e bibliotecas nativas necessárias do executável dentro do ZIP Windows x64, SHA-256 `B9E8598EA405D78ECEFB4853C04B25B8322B6AE38D9F9B81390C320A3C0E105E`. A DLL de Infraestrutura extraída teve SHA-256 `B91CE81EA2C922733945DC7713EF1755566BA42593C3EBAB0AC194BE6BA62178`. O harness abriu a janela nativa e usou um workspace isolado. `tmp/fase05-candidate-f05.4/mongo-gui-package.log` registra o resultado e `mongo-gui-package-hashes.log` a origem dos binários. A captura `package-restored.png` mostra três definições restauradas, duas omitidas e zero falhas ou bloqueios.

#### Seletor nativo de pasta para pacote lógico

Em 17/11/2026, a janela **Ferramentas** no Windows x64 build 26300 usou as bibliotecas do ZIP `0.14.0-f05.5`, SHA-256 `17B0D0E5BC407229C30C377192AED8039B1BB9F976FE23DEF5C384EE833A9620`. O workspace isolado apontou para um MongoDB Community 8.0.34 descartável em Podman/WSL, publicado só em loopback.

**Escolher pasta** abriu o diálogo Win32 `#32770` com o título em pt-BR, o mesmo processo e a janela do Studio como proprietária. O cancelamento devolveu o controle à janela e preservou o caminho, a prévia e a confirmação existentes. Na seleção, o controlador preencheu o campo nativo e confirmou a pasta após a navegação. O Windows devolveu `entrada ação\` com separador final. A janela preservou o caminho Unicode e invalidou a prévia e a confirmação anteriores. A leitura independente confirmou que o destino continuava vazio.

Após novas prévias e confirmação explícita, a importação preservou os bytes BSON e recuperou o índice secundário, o validador e a view. Nenhum recibo ficou pendente. Em `tmp/fase05-candidate-f05.5/`, `mongo-gui-folder-picker.log` registra a rodada aprovada e `Operate-FolderPicker.ps1` contém a automação Win32 limitada à janela do ensaio. A captura inspecionada `folder-picker-restored.png` tem SHA-256 `6CF665DB90EDAC3CA7748E326D9FC84F09D32DBC33ACEBAA5E8577994E64FCC4`. A prova usou comandos dirigidos ao diálogo e um harness que abre a janela. A abertura pelo executável distribuído em perfil descartável e a jornada no Linux nativo seguem pendentes.

### Cadastro gráfico com SCRAM e permissões em Documentos

Em 17/11/2026, um harness com as bibliotecas do ZIP Windows x64 `0.14.0-f05.5`, SHA-256 `17B0D0E5BC407229C30C377192AED8039B1BB9F976FE23DEF5C384EE833A9620`, abriu as janelas nativas **Conexões** e **Ferramentas** no Windows x64 build 26300. O workspace LiteDB era inédito e o MongoDB Community 8.0.34 exigia autenticação. O servidor em Podman/WSL publicou apenas em loopback e restringiu as contas sintéticas a SCRAM-SHA-256.

Os campos do formulário receberam a URI, o usuário e a senha sintética. **Salvar** retornou um perfil com URI sem a senha e referência para o Windows Credential Manager. A leitura dessa referência confirmou o segredo da fixture sem divulgá-lo. **Testar conexão** autenticou os dois perfis e apresentou a versão do servidor. O perfil com papel MongoDB `read` manteve a opção local de somente leitura desmarcada, permitindo exercitar a autorização do servidor.

| Ensaio em **Ferramentas → Documentos** | Resultado observado |
| --- | --- |
| **Carregar prévia** com papel `read` | O documento sintético `_id: 1` apareceu na prévia. |
| **Inserir** com papel `read` | A janela exibiu uma falha de MongoDB com orientação para verificar permissões. Uma leitura independente encontrou o mesmo total de um documento. |
| **Inserir** com papel `readWrite` | A mesma ação confirmou `_id: 2`. A releitura independente pelo perfil leitor confirmou os bytes BSON, inclusive UUID padrão, `Int64` `9007199254740993` e texto acentuado. |
| Remover os perfis sintéticos | A sonda verificou a ausência dos dois alvos no Credential Manager. O contêiner também foi removido. |

A primeira execução normalizou a URI com o driver antes de preencher o formulário e encontrou a recusa do classificador de persistência. A repetição preservou a URI original da fixture, como digitada no cadastro. Em `tmp/fase05-candidate-f05.5/`, `mongo-gui-scram-classifier.log` registra a recusa, e `mongo-gui-scram.log`, `Run-MongoGuiScram.ps1` e `mongo-gui-scram-proof.cs` registram a prova aprovada. Foram inspecionadas as capturas `scram-reader-denied.png` (SHA-256 `E378DC9AE7E5FC52FD297F343BF23AE8CAD52CB6F7EF86C03D5CCCD3B4FD7E41`) e `scram-writer-success.png` (SHA-256 `6B3ADDF4DE76F20D1880C85B80BA05C860C40B72C09DD54FE9E62AF0121B9037`). A sonda usou os comandos da janela e o cofre do usuário atual apenas para suas entradas sintéticas. Permanecem abertas a execução pelo binário distribuído em perfil descartável e as topologias e os ambientes gráficos restantes.

#### Cadastro SCRAM no Windows x64 f05.15

Em 17/11/2026, as janelas Win32 **Conexões** e **Ferramentas** foram abertas com os assemblies do ZIP Windows x64 f05.15 no build 26300. O teste cadastrou e autenticou dois perfis sintéticos no MongoDB 8.0.34 descartável usando SCRAM-SHA-256 e Windows Credential Manager. A prévia com `read` exibiu o documento esperado e a inserção foi recusada. A mesma ação com `readWrite` inseriu um documento e a releitura independente confirmou os bytes BSON, incluindo o `Int64`, o UUID e o texto acentuado. A exclusão dos perfis removeu ambas as referências sintéticas do cofre. Os logs `mongo-gui-scram.log`, `mongo-gui-scram-build.log` e os PNGs inspecionados estão em `tmp/fase05-candidate-f05.15/`. A reabertura a partir do executável distribuído em perfil Windows descartável segue pendente.

### GNOME Keyring e reabertura do perfil Linux

Em 17/11/2026, a sonda Linux x64 autocontida usou as bibliotecas extraídas do tarball `0.14.0-f05.5`, SHA-256 `56E2A27411445E0AD4890D33DDD571594FEAEFB1C303D077BC1CFA00245F571C`. O cliente Ubuntu 24.04 em Podman/WSL abriu uma sessão D-Bus privada como usuário comum, com GNOME Keyring `46.1-2ubuntu0.2`. O MongoDB Community 8.0.34 em outro contêiner exigiu SCRAM-SHA-256. A rede de teste ficou sem portas publicadas.

O salvamento do perfil persistido falhou na releitura do segredo. O monitor registrou apenas o metadado `text/plain` em respostas do cofre. O cliente exigia `text/plain; charset=utf-8` e tratava o retorno do GNOME Keyring como segredo corrompido. O teste com vetor criptográfico independente reproduziu a rejeição. A correção aceita também `text/plain` e mantém a sessão cifrada, a validação do bloco e a decodificação UTF-8 estrita. Os 50 testes focados passaram após a mudança. [Especificação Secret Service](https://specifications.freedesktop.org/secret-service/latest-single/) · [Notas do GNOME Keyring sobre o tipo retornado](https://github.com/GNOME/gnome-keyring/blob/main/NEWS)

| Ensaio com a DLL corrigida | Resultado observado |
| --- | --- |
| Salvar perfil e encerrar o processo | A releitura cifrada confirmou a credencial. O LiteDB persistiu a URI sem a senha e a inspeção dos bytes do arquivo descartável não encontrou a senha sintética. |
| Reabrir o workspace em novo processo | O perfil recuperou a credencial do cofre e autenticou por SCRAM. A consulta projetada preservou `Int64` e UUID. O MongoDB retornou código 13 na tentativa de inserção e manteve um documento. |
| Reabrir sem acesso ao barramento | O cofre retornou `Unavailable`. A resolução da credencial bloqueou o teste de conexão com diagnóstico sanitizado. |
| Excluir perfil | A sonda observou a remoção do perfil e do item correspondente no cofre. |

A primeira repetição substituiu apenas `EsilvaSoft.KapibaraStudio.Infrastructure.System.dll` no harness Release, com SHA-256 corrigido `6BC1AE860866FD0105BC183ED112B2F67A283E82B6490BF82659CFBE1AF2D061`. Em `tmp/fase05-candidate-f05.5/`, `linux-keyring-content-type-before.log` registra o diagnóstico observado, `linux-keyring-fixed.log` guarda a rodada aprovada, `keyring-unit-before.log` e `keyring-unit-after.log` registram os testes e `linux-keyring-proof/` guarda o roteiro.

#### Correção empacotada e rotação da senha

O [candidato local 0.14.0-f05.6](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f056) passou no ensaio com as bibliotecas do tarball Linux x64, SHA-256 `4A2080378F58322ACCA2E41251AC9C3A70FFB3052731199BFF40428D3EDBA75D`. O hash da DLL de sistema usada pela sonda coincidiu com o da DLL extraída do ELF, `89EBB6E50B3D48AE1B3C6E7CC2749620D8D5700C4351BF0C6965EEE5C2346752`.

Além de repetir salvamento, reabertura, negação de escrita e exclusão, a fixture trocou a senha da conta leitora no MongoDB. A senha anterior deixou de autenticar. O mesmo perfil recebeu outra referência de cofre, preservou seu ID e removeu o item anterior. A inspeção do LiteDB descartável após a rotação não encontrou a senha anterior nem a nova. Outro processo autenticou com a nova referência e confirmou os tipos BSON na consulta. A exclusão removeu o último item e o perfil. `tmp/fase05-candidate-f05.6/linux-keyring.log` registra a rodada x64 e `linux-keyring-hashes.log` confirma a origem das bibliotecas.

A repetição ARM64 em Ubuntu 24.04 sob Podman/QEMU usou o tarball `0.14.0-f05.6-linux-arm64`, SHA-256 `AFA6939BEA83A2257A93EFAC2D218D5518B1D08294C9FF704D9D9E177F009999`. O subprocesso convidado reportou `aarch64` e rodou com .NET 10.0.13. A sonda confirmou as mesmas etapas, incluindo o barramento indisponível, a rotação e a remoção. Registros `linux-keyring-arm64.log` e `linux-keyring-hashes-arm64.log`. O MongoDB foi o servidor x64 da fixture.

#### Rotação no GNOME Keyring com o f05.15

Em 17/11/2026, as bibliotecas dos dois tarballs Linux f05.15 foram conferidas por SHA-256 e executadas em sessões D-Bus privadas, com GNOME Keyring 46.1 em Ubuntu 24.04 no WSL 2. O ARM64 usou QEMU. Cada rodada teve um MongoDB 8.0.34 descartável com SCRAM-SHA-256 e papel `read`. O perfil foi salvo com URI redigida. A inspeção do LiteDB confirmou a ausência das senhas sintéticas em texto literal. As operações com segredos usaram a sessão cifrada do Secret Service. Um novo processo reabriu o perfil, leu o BSON esperado e recebeu o código 13 ao tentar gravar. Com o Secret Service indisponível, a releitura da credencial falhou e a conexão foi recusada.

Após a troca da senha no MongoDB, o servidor recusou a anterior. A sonda atualizou o mesmo perfil com nova referência, confirmou a remoção da referência antiga e autenticou novamente em outro processo. Excluir o perfil removeu também o item correspondente do cofre. As duas rodadas passaram. Registros `keyring-proof-{x64,arm64}.log` e `keyring-proof-{x64,arm64}-sha256.txt` em `tmp/fase05-candidate-f05.15/`. A prova cobre o serviço em contêineres. A confirmação em desktops Linux nativos segue pendente.

#### Cancelamento e desbloqueio do cofre

Em 17/11/2026, as bibliotecas do mesmo tarball Linux x64 rodaram numa sonda .NET 10.0.13 em Ubuntu 24.04, sob Podman/WSL. A sessão descartável usou GNOME Keyring `46.1-2ubuntu0.2`, GCR `3.41.2-1build3`, Xvfb e D-Bus privado. O MongoDB Community 8.0.34 exigiu SCRAM-SHA-256 numa rede de teste sem portas publicadas.

| Ação e resultado esperado | Resultado observado |
| --- | --- |
| Bloquear a coleção de login e cancelar a solicitação de desbloqueio. O adaptador deve informar o cancelamento e preservar o perfil. | D-Bus confirmou `Locked=true`. A sonda identificou a janela “Unlock Login Keyring” pelo processo `gcr-prompter` e pressionou Esc. O adaptador devolveu `Cancelled`, o cofre continuou bloqueado e o SHA-256 do LiteDB permaneceu igual. |
| Reabrir o perfil em outro processo e desbloquear com a senha sintética do cofre. O perfil precisa voltar a autenticar e consultar. | A segunda janela abriu e aceitou a senha. D-Bus confirmou `Locked=false`. O perfil autenticou por SCRAM, preservou o `Int64` e o UUID projetados, e a tentativa de inserção da conta leitora recebeu código 13. |
| Repetir indisponibilidade do D-Bus, rotação e exclusão. | A sonda confirmou o bloqueio da conexão sem o cofre, a rejeição da senha antiga, a reabertura com a credencial nova e a exclusão do perfil e do segredo. |

O ensaio foi repetido no cliente Ubuntu 24.04 `aarch64` sob Podman/QEMU com as bibliotecas do tarball ARM64. O hash do tarball e o da DLL de sistema conferiram com o inventário acima. A sonda com .NET 10.0.13 observou os dois diálogos do GCR, confirmou o cancelamento sem alterar o workspace e autenticou no mesmo MongoDB 8.0.34 x64 depois de desbloquear o cofre. A releitura confirmou o BSON e o servidor recusou a escrita do papel `read`.

O roteiro, as compilações e os resultados estão em `tmp/fase05-candidate-f05.6/linux-keyring-prompt-proof/`, nos registros `x64-graphical.log` e `arm64-graphical.log`. As sondas acionaram o diálogo real do cofre em Xvfb com as bibliotecas de produção. A jornada pela janela do Studio em desktops Linux nativos x64 e ARM64 e a validação com leitor de tela continuam pendentes. O barramento AT-SPI estava ausente nas duas sessões.

#### Teste da conexão pelo Studio Linux x64

Em 17/11/2026, o executável distribuído no tarball Linux x64 do candidato `0.14.0-f05.6` reabriu o perfil sintético em Ubuntu 24.04 com Openbox/Xvfb, em Podman/WSL. A sonda preparou o perfil no diretório XDG isolado e saiu antes da abertura do Studio. A automação acionou **Conexões → Testar conexão** pelo barramento AT-SPI. O diálogo do GNOME Keyring abriu com a coleção bloqueada. Após Esc o Studio exibiu “A credencial da conexão não pôde ser validada”, manteve o perfil disponível e deixou o cofre bloqueado. O mesmo botão abriu o diálogo novamente. Após o desbloqueio, a janela confirmou a autenticação no MongoDB 8.0.34 e registrou o horário da conexão no perfil. A inspeção do LiteDB descartável não encontrou a senha sintética.

O roteiro, `studio-x64.log` e as capturas `unlock.png`, `cancelled.png` e `connected.png` estão em `tmp/fase05-candidate-f05.6/linux-keyring-studio-proof/`. As capturas de 1440×1000 foram inspecionadas e mostram o diálogo do sistema, a mensagem após Esc e a confirmação. Este ensaio cobre **Testar conexão** no executável Linux x64. A consulta BSON após desbloqueio foi verificada nos ensaios anteriores com os assemblies do produto. O [ensaio ampliado no f05.8](task-03-falhas-e-concorrencia.md#abertura-do-explorer-após-testar-a-conexão) repetiu a jornada até o Explorer nos dois RIDs Linux sob Xvfb. As provas em desktops Linux nativos seguem pendentes.

#### Console e clipboard pelo portátil Linux

Em 17/11/2026, o tarball Linux x64 do [candidato f05.8](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f058) foi conferido por SHA-256 e aberto em Ubuntu 24.04 com Xvfb/Podman. Depois de autenticar com o perfil SCRAM armazenado no GNOME Keyring, a sonda pressionou `F6`, confirmou o foco no editor pelo AT-SPI e colou a consulta por `Ctrl+V`. A consulta `db.records.find({_id:1}).project({_id:0,qty:1,sku:1}).limit(1)` executada explicitamente retornou um documento com projeção parcial na aba do Console.

O texto do resultado exposto pelo AT-SPI continha `$numberLong` com valor `9007199254740993` e o construtor `UUID("00112233-4455-6677-8899-aabbccddeeff")`. A ação **Copiar JSON** transferiu os mesmos dois campos para o clipboard X11. A verificação leu a seleção de clipboard em outro processo e confirmou a ausência de `_id` e do campo sintético excluído pela projeção. A captura do Console foi inspecionada. [Interface de texto do AT-SPI](https://gnome.pages.gitlab.gnome.org/at-spi2-core/libatspi/iface.Text.html)

**Exportar página** abriu o seletor GTK, com Extended JSON selecionado. A sonda gravou `proof-result.json` no diretório do usuário descartável. O arquivo continha um único documento, com os mesmos dois campos. O verificador comparou o `$numberLong` como texto decimal exato e os bytes do `$binary` com subtipo `04` com o UUID da fixture. O arquivo tem SHA-256 `007CF5412AEEAE3C893A963C9ADC57D3B45ECB5CB0927821A625BF8D28FEFE69`.

Os artefatos x64 estão em `tmp/fase05-candidate-f05.8/linux-query-studio-x64/`, incluindo `studio.log`, `result.txt`, `clipboard.txt`, `query.png`, `save-filename.png` e `exported.json`. A prova usa teclado sintetizado, AT-SPI, clipboard X11 e o seletor GTK em Xvfb. A homologação equivalente em desktop Linux nativo e com leitor de tela segue pendente.

O tarball ARM64 do mesmo candidato repetiu a prova em Ubuntu 24.04 sob QEMU/Xvfb, com o MongoDB 8.0.34 x64 em outro contêiner. A sonda confirmou o foco do editor, os campos projetados no clipboard e a gravação pelo seletor. As exportações dos dois RIDs tiveram o mesmo SHA-256. A captura do Console e a do seletor ARM64 foram inspecionadas. Os artefatos estão em `tmp/fase05-candidate-f05.8/linux-query-studio-arm64-picker/`. As duas execuções finais registraram `STUDIO UI RESULT: PASS`. Nas tentativas anteriores, o seletor usado pela automação confundiu **Salvar** da barra do Studio com **Save** do diálogo GTK. A repetição acionou o botão do diálogo.

#### Edição após projeção com SCRAM no portátil Linux x64

Em 17/11/2026, o executável do [tarball f05.9](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f059) foi exercitado em Ubuntu 24.04 x64, Podman em WSL 2 e Xvfb. Cada rodada usou seu MongoDB 8.0.34 descartável, standalone com SCRAM-SHA-256, e um perfil armazenado no GNOME Keyring. O SHA-256 do tarball foi verificado dentro do contêiner.

O Console consultou `_id:1` com projeção limitada a `_id` e `sku`. Ao abrir **Documentos → Editar…**, o editor trouxe a versão integral, incluindo o `Int64` `9007199254740993` e o campo omitido da projeção. A janela de confirmação identificou a coleção `f05keyring.records` e o `_id` BSON `Int32`. Após confirmação explícita, o papel `read` recebeu uma falha de MongoDB com orientação sobre permissões. O papel `readWrite` recebeu a confirmação de gravação. Em cada instância, uma leitura independente pelo mongosh conferiu todos os campos e o UUID de subtipo `04`. Só o documento da rodada `readWrite` continha o novo estado **edição confirmada**.

As duas rodadas repetiram a consulta projetada, a cópia pelo clipboard X11 e a gravação pelo seletor GTK. Os dois arquivos Extended JSON têm SHA-256 `007CF5412AEEAE3C893A963C9ADC57D3B45ECB5CB0927821A625BF8D28FEFE69`, igual ao da prova inicial. As capturas de sucesso e falha foram inspecionadas. `tmp/fase05-candidate-f05.9/linux-document-studio-x64-confirm/` e `linux-document-studio-x64-read-confirm/` contêm os logs, `edit-confirmation.png`, `edit-result.png`, `readback.json` e `exported.json`. O ensaio usou AT-SPI e eventos X11 em sessão isolada. A jornada em desktop Linux nativo segue aberta.

##### Projeção e edição no f05.15

Em 17/11/2026, o executável do tarball Linux x64 f05.15 repetiu a consulta projetada e abriu a edição com a releitura integral. Três instâncias MongoDB 8.0.34 descartáveis com SCRAM-SHA-256 confirmaram a recusa de gravação para `read`, a gravação explícita para `readWrite` e a preservação da atualização de outro processo depois da leitura e antes da confirmação. A preparação do perfil reutilizou a sonda Secret Service do f05.6. As releituras independentes em mongosh conferiram `Int32`, `Int64` `9007199254740993`, UUID BSON subtipo `04` e o campo omitido da projeção. A exportação do resultado projetado pelo GTK produziu o mesmo SHA-256 `007CF5412AEEAE3C893A963C9ADC57D3B45ECB5CB0927821A625BF8D28FEFE69` nas três rodadas. Logs e PNGs inspecionados em `tmp/fase05-candidate-f05.15/linux-document-studio-x64-read/`, `linux-document-studio-x64-writer/` e `linux-document-studio-x64-conflict/`.

O portátil Linux ARM64 repetiu a jornada `readWrite` sob QEMU e Xvfb. A exportação e a releitura integral final tiveram hashes idênticos aos do x64 com o mesmo papel. As quatro sondas terminaram com código zero. Os contêineres e redes foram removidos. Logs, Extended JSON e captura inspecionada em `tmp/fase05-candidate-f05.15/linux-document-studio-arm64-writer/`. A jornada em desktops Linux nativos segue aberta.

#### Importação avulsa pelo seletor GTK no portátil Linux x64

Em 17/11/2026, o executável do [tarball f05.9](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f059) foi aberto em Ubuntu 24.04 x64 com Podman no WSL 2 e Xvfb. O SHA-256 do tarball foi verificado dentro do contêiner. O Studio conectou ao MongoDB 8.0.34 com SCRAM-SHA-256 e papel `readWrite`, usando o perfil armazenado no GNOME Keyring. Após conectar, a sonda de servidor removeu a coleção usada na preparação e confirmou que o banco estava vazio.

Na janela **Ferramentas → Operações e dados → Transferir**, **Escolher arquivo** abriu o seletor GTK. A seleção de `entrada ação.json` retornou à janela com o caminho Unicode. A prévia mostrou `f05keyring.imported` e os tipos dos campos. O nome de banco incorreto manteve o botão de importação desabilitado. Reabrir o seletor e cancelar preservou o caminho, a prévia e a confirmação. Alterar a coleção limpou a prévia e a confirmação. Antes da gravação, uma leitura independente ainda encontrou zero coleções. Depois de refazer a prévia, digitar o banco correto e confirmar no botão, a janela informou um documento importado. O mongosh confirmou o único documento em Extended JSON canônico, incluindo `ObjectId`, UUID de subtipo `04`, `Int64` `9007199254740993`, `Decimal128` `123.45` e o texto **Ação, azul**.

O mesmo percurso passou para `entrada ação.ndjson` e `entrada ação.csv`, cada um em um MongoDB descartável próprio. A prévia CSV recusou o mapeamento inválido e só liberou a confirmação após o mapeamento explícito de todas as colunas, incluindo `id` para `_id` como `ObjectId`, `qty` como `Integer64` e `sku` como `UuidStandard`. As três releituras independentes geraram o mesmo `readback.json`, SHA-256 `0376C681A7672CA4071FE6257F67DA8DE0F0D4672C8DC441F9763EBEEBA301BB`. Os contêineres e redes de teste foram removidos.

Foram inspecionadas as capturas do seletor e do resultado para array JSON e a captura do resultado para CSV. Os registros estão em `tmp/fase05-candidate-f05.9/`, nas pastas `linux-import-json-array-r3/`, `linux-import-ndjson/` e `linux-import-csv/`. Cada pasta contém `run.log`, `preview-after-cancel.txt`, `final-preview.txt`, `import-result.png` e `readback.json`. O CSV inclui `invalid-mapping.txt`. As primeiras tentativas do roteiro precisaram de um clique X11 para o item de menu e do reconhecimento do título completo de Ferramentas. A prova usou Xvfb e automação AT-SPI. A jornada em desktop Linux nativo permanece aberta.

#### Navegação por pasta e troca de filtro no GTK x64

Em 17/11/2026, duas rodadas adicionais usaram o mesmo executável Linux x64 do f05.9 em WSL 2 com Xvfb e MongoDB 8.0.34 separado por rodada. O roteiro informou apenas a pasta inicial ao GTK, abriu a subpasta `fixtures` pela lista e a encontrou com o filtro inicial **JSON array**. O arquivo JSON estava visível e o arquivo do outro formato não aparecia. A troca para **NDJSON** ou **CSV** exibiu o arquivo correspondente com nome Unicode. O roteiro selecionou o arquivo por duplo clique na lista. O Studio recebeu o caminho correto nos dois casos.

As duas importações terminaram com código zero, com o destino vazio até a confirmação e o mesmo SHA-256 de releitura da rodada inicial. Foram inspecionadas as capturas de NDJSON antes e depois da troca de filtro. Os registros, árvores AT-SPI e PNGs estão em `tmp/fase05-candidate-f05.9/linux-import-ndjson-x64-browse-8100e870/` e `linux-import-csv-x64-browse-09a29d31/`. O roteiro `Test-LinuxImport.ps1` usa `-Browse` para esse percurso. A prova de navegação e troca de filtro cobre Linux x64 em laboratório.

#### Repetição no portátil Linux ARM64

Em 17/11/2026, três rodadas repetiram o percurso com o executável do tarball Linux ARM64 `0.14.0-f05.9`, SHA-256 `267024B0219A359F7338AA6E58800442498616652930ADB43A61A995FFDA7BD6`. O cliente registrou `aarch64` em Ubuntu 24.04 sob QEMU e Xvfb no WSL 2. Cada rodada usou um MongoDB 8.0.34 x64 próprio com SCRAM-SHA-256. Uma sonda separada preparou o perfil descartável no GNOME Keyring antes de o executável distribuído abrir e autenticar.

Array JSON, NDJSON e CSV terminaram com código zero. Cada banco ficou vazio até a confirmação, e as três releituras independentes tiveram o mesmo SHA-256 do resultado x64. O CSV também recusou o mapeamento inválido. Na captura inspecionada da abertura do seletor para NDJSON, o filtro inicial era **JSON array**. A automação informou o caminho Unicode pelo campo de localização do GTK. A seleção de arquivos por navegação e troca de filtro ficou fora dessa rodada.

Os registros e capturas ficaram em `tmp/fase05-candidate-f05.9/linux-import-json-array-arm64-3ea50688/`, `linux-import-ndjson-arm64-70a24e8e/` e `linux-import-csv-arm64-86a46fce/`. O roteiro local `Test-LinuxImport.ps1` aceita `-Rid arm64` e `-Format json-array|ndjson|csv`. Os contêineres e redes descartáveis foram removidos. A prova em desktop Linux ARM64 nativo segue pendente.

#### Exportação e restauração do pacote lógico no portátil Linux x64

Em 17/11/2026, o executável do tarball Linux x64 `0.14.0-f05.9`, SHA-256 `43624A5AE749FF4B88635DB617D6D2688BF37AA344C0C6900FCD7DAD6BF61349`, rodou em Ubuntu 24.04 com WSL 2 e Xvfb. O Studio autenticou via SCRAM-SHA-256 em um MongoDB 8.0.34 descartável com perfil guardado no GNOME Keyring.

Em **Ferramentas → Operações e dados → Transferir**, **Exportar banco selecionado** criou o manifesto de dois namespaces com um documento. Após a exportação, a sonda de servidor esvaziou o banco descartável. O seletor GTK foi cancelado uma vez e, na reabertura, devolveu a pasta **entrada ação** selecionada pela lista. O Studio mostrou `records` e `visible_records` na prévia e classificou o índice obrigatório `_id_` como idêntico e omitido. O mongosh confirmou que as prévias do pacote e das definições mantiveram o destino vazio.

Após digitar o nome do banco e confirmar, o Studio informou três definições restauradas, duas omitidas, zero falhas e zero bloqueios. O mongosh confirmou os valores e os tipos do documento em Extended JSON canônico, a chave ascendente do índice `qty_1` e a projeção `_id` e `qty` da view `visible_records`. Uma inserção com `qty` textual recebeu o código 121 do validador e manteve a contagem em um documento. O `readback.json` tem SHA-256 `0376C681A7672CA4071FE6257F67DA8DE0F0D4672C8DC441F9763EBEEBA301BB`.

A rodada aprovada está em `tmp/fase05-candidate-f05.9/linux-package-x64-39b0218c/`, com `run.log`, `export-manifest.json`, `definitions-preview.txt`, `import-result.txt` e as capturas. A captura inspecionada `package-restored.png` tem SHA-256 `EBBFFCF571980567DD05C0EDF3A03C184254D02493506AAF7E3B86C5604C6F1F`. Nas tentativas iniciais, o roteiro de laboratório precisou ajustar a seleção no GTK, reconhecer o texto da prévia e aceitar `system.views` na verificação de namespaces. Os contêineres e redes foram removidos. O ensaio cobre o pacote íntegro em Xvfb. A prova equivalente em desktop Linux nativo permanece aberta.

##### Divergência de SHA-256 após a prévia

Em nova rodada com o mesmo tarball Linux x64, ambiente e versão do MongoDB, a sonda alterou um byte de `collection-001.extended.json` depois das duas prévias e antes da importação. O Extended JSON continuou válido. A troca de `azul` para `Azul` mudou o SHA-256 de `B89D53312B93258E5B10F28364209DB340354421AB47C177CC36D6F3254BDB33`, que constava no manifesto, para `9A8D48A3C5DEEF6E3DA6AB2EA7249586FFCEED37EF8EB5290807A41A2765247C`.

O Studio recusou o arquivo e exibiu a divergência no rodapé. O painel manteve a última linha de progresso, **Validando origem**, com zero inserções e modificações. O mongosh confirmou zero namespaces após a recusa. Na mesma janela, a sonda repôs os bytes originais, repetiu as prévias e confirmou a importação. A releitura independente coincidiu com a da rodada íntegra e confirmou novamente o índice, a view e o código 121 do validador.

O roteiro local `Test-LinuxPackage.ps1 -TamperAfterPreview` terminou com código zero. Os registros estão em `tmp/fase05-candidate-f05.9/linux-package-x64-tamper-0dcd3245/`, incluindo `payload-hashes.txt`, `tamper-rejected.txt`, `run.log` e `readback.json`. A captura inspecionada `tamper-rejected.png` tem SHA-256 `44265E9561CF0BC3B655496E0CE3B6C19985AAD4FFD5BBB1E9F56F59000C2E43`. A prova cobre a alteração entre as prévias e a execução em Linux x64 com WSL 2 e Xvfb.

##### Estado final da validação da origem

O teste de regressão reproduziu a última etapa `Validating` porque a validação da origem ocorre antes do bloco que reporta falhas de gravação. A correção encerra a pré-validação do pacote lógico com `SourceValidationFailed` em caso de erro, preservando os últimos contadores conhecidos e a exceção original. O painel mostra **Falha na validação da origem**, enquanto a barra de status mantém o diagnóstico. O recorte de importação e da janela Ferramentas passou com 59 testes. Os logs são `import-progress-repro.log` e `import-progress-final-tests.log`.

Em 17/11/2026, a build diagnóstica Release `0.14.0-f05.9-progress` do código local, tarball Linux x64 com SHA-256 `31040F2EA6FE89020AFA6AC736847BFCD1982893C00C169A44CF7979E939C981`, repetiu o ensaio em WSL 2 com Xvfb. A captura inspecionada registra o novo estado, zero inserções e zero modificações. O mongosh confirmou zero namespaces após a recusa. Depois de repor o arquivo íntegro e repetir as prévias, a leitura independente preservou o mesmo SHA-256 canônico do documento e confirmou a view, o índice e a rejeição do validador. Registros em `tmp/fase05-candidate-f05.9/linux-package-x64-b7e95891/`, incluindo `terminal-progress.txt`, `run.log` e `tamper-rejected.png`, de SHA-256 `DCCA38B5FDF239FC0747ED6EEB5601175F98BAC88473CEC987AAD1C6BAEB3147`.

##### Repetição no candidato f05.10

Em 17/11/2026, os executáveis dos dois [tarballs Linux f05.10](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0510) repetiram o ensaio em Ubuntu 24.04, WSL 2 e Xvfb. O ARM64 usou QEMU. Cada rodada usou um MongoDB 8.0.34 x64 descartável com SCRAM-SHA-256.

Os dois portáteis recusaram o byte alterado, mostraram **Falha na validação da origem** e mantiveram o MongoDB vazio até a nova confirmação. Com os bytes originais repostos, o mongosh confirmou o mesmo SHA-256 do documento e verificou o índice `qty_1`, a projeção de `visible_records` e o código 121 do validador. Foram inspecionadas as capturas de recusa nos dois RIDs. Logs, capturas e releituras em `tmp/fase05-candidate-f05.10/linux-package-progress-x64-932bfee0/` e `linux-package-progress-arm64-7ca94e6f/`. A prova usa os portáteis auditados em laboratório. O desktop Linux nativo permanece pendente.

##### Pacote lógico no f05.15

Em 17/11/2026, o executável do tarball Linux x64 f05.15 exportou o pacote e manteve o destino vazio durante a prévia e a revisão das definições. A sonda alterou um byte do Extended JSON após a prévia. O Studio recusou a importação pelo SHA-256, encerrou o progresso em **Falha na validação da origem** e o mongosh confirmou que o destino continuou vazio. Após repor a origem íntegra e repetir as prévias, a restauração preservou os valores e tipos BSON e recuperou `qty_1`, a view `visible_records` e o validador, que recusou um `qty` textual com código 121. O ensaio usou MongoDB 8.0.34 com SCRAM-SHA-256 e Xvfb em WSL 2. Logs, releitura e PNGs inspecionados em `tmp/fase05-candidate-f05.15/linux-package-progress-x64-b6592f9d/`.

O executável Linux ARM64 repetiu o ensaio sob QEMU. A captura confirmou o estado terminal com zero inserções e modificações. As duas releituras em Extended JSON canônico tiveram SHA-256 `0376C681A7672CA4071FE6257F67DA8DE0F0D4672C8DC441F9763EBEEBA301BB`. O preparo dos perfis usou a sonda Secret Service com as bibliotecas do mesmo f05.15 em cada RID. Registros ARM64 em `tmp/fase05-candidate-f05.15/linux-package-progress-arm64-c4b21c8b/`. A execução em desktops Linux nativos permanece pendente.

Na janela Win32 com os assemblies do ZIP Windows x64 f05.15, o MongoDB 8.0.34 descartável também permaneceu vazio após a recusa por SHA-256. O Windows UI Automation leu o nome **Resultado da importação do pacote**, o estado terminal e zero inserções e modificações. Trocar para o pacote íntegro invalidou a confirmação anterior e a restauração exigiu nova prévia das definições. Uma releitura confirmou o BSON byte a byte, a projeção da view, o índice e a recusa do tipo inválido com código 121. Nenhum recibo permaneceu pendente. Registros `mongo-gui-package-driver.log`, `windows-package-validation-uia.txt` e PNGs inspecionados em `windows-package-win32/`, sob `tmp/fase05-candidate-f05.15/`.

#### Aggregate pelo Console distribuído

Em 17/11/2026, o [portátil Linux x64 f05.10](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0510) rodou em Ubuntu 24.04, WSL 2 e Xvfb. A conta sintética usou SCRAM-SHA-256 e papel `read` em um MongoDB Community 8.0.34 descartável, com três documentos em `f05keyring.records`.

O roteiro focou o editor com F6, colou a chamada `db.records.aggregate` e executou pelo Console. O pipeline usou `$match` para escolher dois documentos, `$sort` para ordenar a entrada do agrupamento, `$group` para somar os valores `Int64` e selecionar o primeiro UUID e `$project` para retirar `_id`. O cabeçalho do resultado identificou o perfil, o banco, a coleção e a operação. O resultado formatado, o clipboard X11, o arquivo gravado pelo seletor GTK e a consulta independente do mongosh concordaram no total `9007199254740995` de tipo `Int64`, na contagem `2` de tipo `Int32` e no UUID de subtipo `04`. O mongosh confirmou os três documentos e a mesma coleção depois da execução.

A repetição x64 e a rodada ARM64 sob QEMU passaram com código zero. A exportação dos dois RIDs teve SHA-256 `1B6ADE507D0FD0FAA29DC71524F482FC7E1A2989E480E825967BAB620F274F5E`, e as capturas do Console foram inspecionadas. O primeiro comparador x64 esperava um inteiro JSON simples no clipboard e ignorava o cabeçalho do resultado. Com as asserções alinhadas ao Extended JSON canônico e ao cabeçalho, a releitura dos artefatos originais também passou.

Os registros estão em `tmp/fase05-candidate-f05.10/linux-aggregate-x64-e0cd9b50/` e `linux-aggregate-arm64-3688bd75/`, incluindo `run.log`, `result.txt`, `clipboard.txt`, `exported.json`, `mongosh.json` e `aggregate.png`. O comparador da primeira rodada x64 ficou em `linux-aggregate-x64-a4f6cc4a/compare.log`. O ensaio cobre uma agregação de leitura no Console dos dois portáteis Linux. A prova equivalente nos desktops nativos permanece aberta.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial. O estado dos requisitos continua no catálogo MVP.
