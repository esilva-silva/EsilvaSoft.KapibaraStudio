# KS-US06-T01 — Listar o repositório do agente no download

**Estado de execução:** concluída em 2026-12-11; testes automatizados e download real Explicit aprovados. **Versão-alvo:** v0.11.0.

**User story:** [KS-US06 — Encontrar, baixar e escolher o modelo de cada papel](README.md). **Requisitos relacionados:** MVP-012, MVP-013. **Entregas oficiais:** F02-E05.

[Índice IA local](../README.md) · [Critérios da fase oficial](../../../docs/MVP/fases/fase-02-v0.11.0.md) · [Tarefas da fase 02](../../fase-02-v0.11.0/README.md)

## Objetivo e dependências

Acrescentar o pacote do agente publicado aos repositórios padrão do download.

**Depende de:** KT-US09-T02 — Publicar o pacote do agente (repositório de modelos `KapibaraStudio.MongoIA`, `tasks/us-09-publicacao-e-entrega/task-02-publicar-agente.md`)

## Referências obrigatórias

- [Regras do repositório](../../../AGENTS.md)
- [Regras comuns e comandos](../../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../../docs/MVP/02-requisitos-e-estado.md)
- [Validação e evidências](../../../docs/MVP/06-validacao-e-evidencias.md)
- [Contrato de IA local](../../../docs/MVP/contratos/ia-local.md)

## Execução

- [x] Adicionar repositório e variantes do agente a `DefaultRepositories`, conforme a nota de entrega.
- [x] Estender `HuggingFaceKapiCoderCatalogTests` com `HttpMessageHandler` falso.
- [x] Conferir tamanho, licença e requisitos exibidos antes do download.
- [x] Executar localmente a guarda `RealModelHubAccessIsConfinedToExplicitLocalModelTests`.
- [x] Atualizar os documentos oficiais afetados quando o comportamento mudar e registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

O agente aparece no catálogo com dados corretos; nenhum teste do CI acessa o Hub real.

- **Automatizável:** testes de comportamento e de falha da alteração, mais restore, build e testes das regras comuns; usam runtime e `HttpMessageHandler` falsos e não carregam modelo.
- **Real/manual:** download real é manual e Explicit.
- **Conclusão:** todos os critérios obrigatórios aprovados e vinculados à entrega oficial. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

Preencher ao executar; nenhum resultado novo é declarado neste arquivo.

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | Base `1a0eb45`, master. Commits da tarefa: `33015e5` (listagem), `6e742bb` (download real), `189c97f` (seleção como modelo do agente), `4be51c7` (documentação de uso) e `043fc6f` (correções de rede, preferências, anexos e tools no app). Alterações: `AgentModelPublications`, `HuggingFaceModelSource.DefaultRepositories`, a chave `remoteHintAgentDirectMlFp16` em 4 idiomas, testes de catálogo, de UI, Snapdragon e de localização, o teste Explicit `AgentPublicDownloadManualTests` e `docs/MVP/contratos/ia-local.md` |
| Data, responsável, ambiente e versões | 2026-12-11; Windows 11. O SDK 10.0.4xx exigido pelo `global.json` não está instalado (só restou o 11.0.101). Build e testes rodaram com o SDK 11 (`rollForward` temporário, revertido, e CA2026/CA2027 rebaixadas a aviso só nessa execução) |
| Cenários, comandos, esperado e observado | Nota de entrega: `reports/export/agent_v2_publication.md` do repositório de modelos. O agente aparece por último, fixado no commit `8924b7facc547925a5aaec252110f623897be352` (tag `v0.2.0-preview`), com licença apache-2.0, tamanho, dica "candidato não qualificado" e pasta `KapiCoder-Mongo-Agent-ONNX-dml-fp16`; uma revisão forjada é recusada; um commit divergente no Hub tira só o agente da lista. Testes afetados: 51 aprovados. Suíte completa: 5438 aprovados e 1 falha não relacionada (`ClaudeCodePlanTests.AttachmentsCountTowardsTheInputLimitAndFailTypedWithoutAnyProcess`, bloqueada por variável de ambiente do Claude Code porque a execução ocorreu dentro de uma sessão dele) |
| Resultado por critério | Catálogo e testes falsos: aprovados. Download real manual: aprovado em 2026-12-11. `AgentPublicDownloadManualTests` baixou 8.128.309.601 bytes do commit `8924b7fa…` em 2 min 9 s, conferiu os sha256 do `kapicoder_manifest.json` e o catálogo validou o pacote com capacidades Chat, Agent, Tools e Reasoning. Depois do download (commit `189c97f`), o pacote vira o modelo do agente sem mudar o do autocomplete. Uso real: o `LocalAgentProvider` do commit `189c97f`, via KapiLab WinML, rodou o pacote baixado na RX 7800 XT no corpus do bake-off do repositório de modelos (J167; 45 tarefas, semente 7): 41/45 aprovadas, 45/45 concluídas, sem tool call inválida. O agent-v2 fez 44/41/45 nas sementes 7/11/13 com o KapiLab `1810888`; ver `reports/export/agent_v2_publication.md` no repositório de modelos |
| Evidência oficial e artefatos sanitizados | Comportamento consolidado no [contrato de IA local](../../../docs/MVP/contratos/ia-local.md) (pacote publicado, rede e hardware no download, agente local no app) e no [contrato de tools](../../../docs/MVP/contratos/tools-agentes.md) (`LocalToolExposureStage`); estado em MVP-012/MVP-013 do [catálogo](../../../docs/MVP/02-requisitos-e-estado.md). Sem artefatos binários versionados |
| Correção da listagem no app (2026-12-11) | Sintoma: as preferências ficavam em "Carregando modelos do Hugging Face…" e o agente não aparecia. Causa medida: nesta rede o IPv6 não conecta ao Hugging Face (`curl -6` estoura o tempo; `curl` pelo IPv4 responde em 0,45 s), e o `HttpClient` padrão do .NET estourava 30 s em todas as URLs da listagem. Correção: `DualStackConnector` (disputa IPv6/IPv4) no `HuggingFaceModelSource`, listagem dos repositórios em paralelo e GPU mostrada = a de maior memória dedicada (antes aparecia o iGPU de 485 MB). Testes sem rede do conector, da listagem paralela e do probe aprovados; o teste Explicit de metadados reais `PublishedCatalogListsTheCurrentFamiliesWithoutInstallingWeights` listou em 1 s |
| Download e uso no app (2026-12-11) | Build local do Studio com as correções desta task, nesta máquina. Pelas preferências, a lista carregou em segundos com as 8 variantes. A GPU mostrada foi a "AMD Radeon RX 7800 XT (DirectML, 15,8 GB)". O botão Baixar trouxe o `KapiCoder-Mongo-Agent-ONNX-dml-fp16` (cerca de 8,1 GB, cerca de 27 MB/s) para `%LOCALAPPDATA%\EsilvaSoft\KapibaraStudio\Models`, e o pacote ficou como modelo do agente. Três bloqueios apareceram no caminho e foram corrigidos: (1) Salvar ficava travado porque os campos de tokens ficavam vazios; a troca das sugestões da ComboBox editável escrevia texto vazio no binding, e foi isso que se corrigiu; (2) o turno falhava com `AttachmentsRefused`, porque o resolvedor de anexos exigia o consentimento de destino externo também para o agente local; (3) depois, o turno falhava com `LocalToolsUnavailable`, porque o Desktop não liberava nenhuma tool para o agente local; agora ele tem o estágio próprio `LocalToolExposureStage = Metadata`. Com as três correções, a pergunta "Em uma frase: para que serve um índice no MongoDB?" foi concluída no painel com raciocínio de 362 tokens em 14 s e resposta correta. O processo do Studio usou 11,5 GB de memória dedicada em um único adaptador, o que só é possível na RX 7800 XT. Testes novos: `TokenBudgetValuesSurviveTheModelRefreshWhenTheWindowOpens`, `TheLocalAgentResolvesContextWithoutExternalDestinationConsent` e `TheLocalAgentGetsTheMetadataToolsWithoutGrantingThemToOtherInProcessProviders`. Suíte completa com o SDK 11 (`rollForward` temporário, revertido): Infrastructure.Agents.Tests 403/403; UnitTests 3.851 aprovados e 20 ignorados; IntegrationTests 1.196 aprovados, 20 ignorados e 2 falhas não relacionadas: `AttachmentsCountTowardsTheInputLimitAndFailTypedWithoutAnyProcess` (variáveis do Claude Code herdadas da sessão) e `LegacyV1DocumentIsListedButNeverAuthorizesAndIsOnlyReplacedByAnExplicitV2Grant` (trava de `WORKSPACE-LOG.DB.tmp` na limpeza; passou 3 vezes isolada) |
| Opção B do agente (2026-12-11) | Pedido do usuário: publicar o agent-v4 como opção B e oferecê-lo no download. Repositório público `esilva/KapiCoder-Mongo-Agent-B-ONNX`, tag `v0.4.0-preview` = commit `b58f4fcf8bb9b525ca1c38602532333eb8d86869`; nota de entrega em `reports/export/agent_v4_publication.md` do repositório de modelos. O catálogo lista a opção B logo depois da A, fixada nesse commit, com a chave `remoteHintAgentBDirectMlFp16` em 4 idiomas, e instala em `KapiCoder-Mongo-Agent-B-ONNX-dml-fp16`. Testes de catálogo, UI e localização aprovados, com `HttpMessageHandler` falso; `AgentPublicDownloadManualTests` (Explicit) agora cobre as duas opções. Download real aprovado pelo usuário e feito em 2026-12-12: `AgentPublicDownloadManualTests` da opção B aprovado (8.128.309.617 bytes em 1 min 37 s, sha256 de todos os arquivos conferido, validação `Valid` com Chat, Agent, Tools e Reasoning); o pacote foi movido para `%LOCALAPPDATA%\EsilvaSoft\KapibaraStudio\Models\KapiCoder-Mongo-Agent-B-ONNX-dml-fp16`. A primeira tentativa recebeu HTTP 429 do Hub (limite anônimo de 500 chamadas por 5 min) e passou ao repetir |
| Limitações e bloqueios | O pacote é candidato não qualificado (reprova gates T4) e só tem GPU DirectML. Próximo passo: separar os papéis autocomplete e agente na escolha (KS-US06-T02) |

Não armazenar credenciais, texto de raciocínio ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial; o estado dos requisitos continua no catálogo MVP.
