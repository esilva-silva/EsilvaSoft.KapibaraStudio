# KapiLab

**PR 3 — 11/10/2026:** catálogo local completo por modo e host de fixture real com 315 casos, replay de 44 passos e comparador externo de 500 chamadas. [Contrato e comandos](Fixtures/kapi-sim/README.md), [aceite e limites](../../docs/MVP/09-baseline-de-validacao.md). Os parágrafos de invocação/replay v1 abaixo descrevem as rotas legadas `--in`; a nova rota é `catalog invoke --fixture`.

Console local para inspecionar pacotes e comparar os contratos da IDE. O projeto fica fora da solução principal e não compõe Desktop, Benchmarks, DI global, LiteDB do usuário ou cofre.

## Build

O backend padrão segue `Directory.Build.props` (WinML no Windows e Cpu nos demais ambientes). Para restaurar, compilar e testar explicitamente:

```powershell
./scripts/lab/build_kapilab.ps1 -Backend Cpu -Test
./scripts/lab/build_kapilab.ps1 -Backend Cpu -Offline -Publish
./scripts/lab/build_kapilab.ps1 -Backend WinML -Offline -Publish
```

Os lockfiles do KapiLab são próprios por backend. A solução principal não restaura este console; o wrapper acima valida seus projetos. Em rede isolada, `-Offline` mantém restore locked e desativa apenas a auditoria online de vulnerabilidades do NuGet, indisponível sem acesso ao feed: `./scripts/lab/build_kapilab.ps1 -Backend Cpu -Offline -Test`. Em ambiente com rede, deixe `-Offline` desativado para manter essa auditoria.

Scripts de avaliação Python usam por padrão o apphost publicado listado em `tools/kapilab.lock.json`; antes de cada comando, o wrapper confere SHA-256 do apphost e hash determinístico de todos os arquivos publicados. O lock separa Cpu/WinML e registra RID, GenAI, runtime e commit/dirty. A publicação local atual é framework-dependent `win-x64`, exige .NET 10 instalado e fica em `artifacts/f7b/publish/` (ignorado pelo Git). Chamar `run(..., dotnet_executable=...)` opta explicitamente por desenvolvimento via `dotnet run --no-build`. Em ambas as rotas, o subprocesso não usa shell, tem timeout/workspace explícitos e ambiente filho allowlist; a única variável de aplicação permitida é `KAPILAB_MONGO_URI`, validada para `mongodb://` com host loopback explícito (sem SRV ou múltiplos hosts). O wrapper vincula o resumo JSON em stderr ao comando solicitado e exige que seu exit code coincida com o processo. A função `run(*args, expect=0, workspace=..., expected_backend=..., expected_genai=..., backend=...)` retorna `(returncode, stdout, summary)`; o preflight opcional consulta `env`. Códigos inesperados 6–9 viram exceções tipadas. Publicação Cuda, ARM64 e Linux ainda não estão habilitadas.

## Comandos disponíveis

`catalog knowledge export` usa `KnowledgeCatalog`/`LanguageCatalogSource` e o recurso embarcado do editor, sem reler o JSON por fora. Exporta 475 símbolos estáticos em 20 kinds no checkout validado, com todos os campos de linguagem, exceto `Scope`, `Field` e evidência do usuário. Fontes de metadados são excluídas antes da consulta. Ordenação ordinal kind/name/id; SHA-256 do JSON UTF-8 indentado sem `snapshotSha256`; escrita atômica e caminhos protegidos. `source` identifica hash do recurso embarcado e commit/dirty da IDE. `all` é o padrão; `mql` inclui símbolos Mql, `console` inclui Console/Mql, `dsl` restringe categorias dsl/connection-pool. O vocabulário acompanha o filtro e preserva aliases visuais de DSL em all/console/dsl; `GetDatabase`, `GetCollection` e `ConnectionPull` são aliases do highlighter, não APIs aceitas pelo runtime. `check` valida hashes dos snapshots, lista added/removed/changed por ID e alterações do vocabulário; retorna 0 sem mudança ou 7 em drift. Mudanças apenas de commit/dirty não constituem drift de símbolos.

O script manual `scripts/lab/parity_editor_context_v1.py` compara a referência Python externa, carregada somente para leitura, com o renderer e tokenizer GenAI reais. A prova de 10/10/2026 passou 2.000 registros (1.300 reais + 700 sintéticos), zero divergências. Os [contratos de avaliação](../../docs/MVP/contratos/ia-local.md) definem pacote, paridade e limites; a [baseline consolidada](../../docs/MVP/09-baseline-de-validacao.md) registra resultados e pendências, e os comandos abaixo descrevem a reprodução local. Cada relatório Python é validado contra links/colisão com insumos e escrito atomicamente, com limpeza do temporário em falha. Isso não homologa chat, treino ou 2.000 registros exclusivamente reais.

```text
kapilab env [--expect-genai <versão>] [--expect-backend <backend>]
kapilab npu inventory
kapilab guidance smoke --package <diretório> --prompt-file <arquivo> --grammar-file <arquivo> [--device cpu|gpu] [--max-tokens 64]
kapilab model inspect (--package <diretório> | --models-dir <diretório>) [--hardware]
kapilab model validate (--package <diretório> | --models-dir <diretório>) [--hardware] [--strict-kapi] [--verify-hashes]
kapilab model run autocomplete --package <diretório> --in <records.jsonl> [--device auto|cpu|gpu|npu]
kapilab model run chat --package <diretório> --in <chat.jsonl> [--device auto|cpu|gpu|npu] [--context-tokens <n>] [--max-tokens 256] [--limit 100]
kapilab bench autocomplete --package <diretório> --in <records.jsonl> [--warmup 1] [--iterations 1] [--out <arquivo.jsonl>]
kapilab bench autocomplete --matrix <matrix.json> --in <records.jsonl> [--out <report.json>]
kapilab bench chat --package <diretório> --in <chat.jsonl> [--device auto|cpu|gpu|npu] [--context-tokens <n>] [--max-tokens 256] [--limit 100] [--warmup 1] [--iterations 1]
kapilab bench chat --matrix <matrix.json> --in <chat.jsonl> [--context-tokens <n>] [--out <report.json>]
kapilab contract render --in <records.jsonl> [--contract editor-context-v1|editor-context-v2|local-agent-fim-v0]
kapilab contract tokenize --package <diretório> --in <render.jsonl> [--context-tokens 2048] [--completion-tokens 32] [--out <tokens.jsonl>]
kapilab contract diff --expected <tokens.jsonl> --actual <tokens.jsonl> [--out <diff.json>]
kapilab parity compare --in <observations.json> [--tolerances <tolerances.json>] [--out <parity.json>]
kapilab catalog export --provider <id> [--surface in-process|session-channel] [--mode Agent|Planning|Automatic|AskConfirmations] [--max-result-bytes 65536] [--out <snapshot.json>]
kapilab catalog export-plan --provider <id> --in <synthetic-plan.json> [--out <snapshot.json>]
kapilab catalog check --expected <baseline.json> --actual <current.json>
kapilab catalog knowledge export [--dialect mql|console|dsl|all] [--out data/lab/knowledge-catalog.json]
kapilab catalog knowledge check --expected <baseline.json> --actual <current.json>
kapilab catalog plans --in <plan-cases.json> [--out <plan-snapshot.json>]
kapilab catalog invoke (--in <legacy.json> | --fixture <fixture.json>) [--out <report.json>]
kapilab fixture seed --fixture <fixture.json>
kapilab agent replay --in <replay-cases.json> [--out <report.json>]
kapilab agent run --package <pacote-agente> --in <agent-tasks.json> [--out <report.json>] [--device auto|cpu|gpu|npu] [--standalone-gpu|--via-queue] [--context-tokens <n>] [--task-timeout <s>] [--session-mode] [--seeds <a,b,c>] [--thinking default|on|off] [--think-budget <n>]
kapilab agent bench --allow-benchmark --package <pacote-agente> --in <agent-tasks.json> [--warmup <n>] [--iterations <n>] [mesmas opções de agent run]
kapilab agent formats --package <pacote-agente> [--profile ocean-fp16] [--contract package|v1|v2] [--task <tarefa>] [--variant all|automatic|paired] [--split all|train|eval] [--limit <n>] [--seed <n>] [--thinking default|on|off] [--device auto|cpu|gpu|npu] [--standalone-gpu|--via-queue] [--context-tokens <n>] [--case-timeout <s>] [--resume] [--out <report.json>]
kapilab agent formats-rescore --in <report.json> [--domain <dominio.json>] [--out <report.json>]
kapilab matrix run --in <process-matrix.json> [--out <report.json>]
kapilab report evaluate --gates <gates.json> --evidence <run-evidence.json> --out reports/lab/report.json
kapilab report merge <report.json> <report.json> [...] --out reports/lab/merged.json
kapilab --workspace <workspace> samples generate --seed <inteiro> [--count 100] [--index <índice>] [--out data/lab/samples.jsonl]
kapilab --workspace <workspace> samples tool-formats [--profile ocean-fp16] [--domain <domínio kapi-sim>] [--out tmp/tool-formats.jsonl]
kapilab --workspace <workspace> samples tool-formats-export --out-dir <pasta> [--profile ocean-fp16] [--tokenizer-package <pacote>]
kapilab samples tools-bridge [--profile ocean-fp16]
```

`samples generate` constrói apenas exemplos sintéticos a partir de seed e índice; não aceita arquivo/dataset de entrada,
não acessa MongoDB e não executa a consulta. Cada linha `kapilab-synthetic-samples-v1` informa `split=lab`,
`origin=synthetic` e `execution=skipped`. Comparadores numéricos e estágios são selecionados dos catálogos do editor;
o teste de diversidade com seed fixa cobre 400 casos e confere reprodutibilidade, operadores, estágios, campos, sintaxe
com `MongoCodeValidator` e classificação pelo parser/contexto/cursor da IDE. Essa validação cobre sintaxe/contexto local,
não compatibilidade semântica com um servidor MongoDB. `--index N --count 1` reproduz exatamente a linha N do lote com a
mesma seed. Lotes aceitam 1–10000 registros e no máximo 64 MiB; a escrita em arquivo é atômica e limitada a `data/lab`,
`reports/lab` ou `tmp`. Essas amostras não constituem dataset de treinamento.

`samples tool-formats` gera o dataset de formatos das mensagens de tool do contrato `local-agent-qwen3-v2` (JSON compacto e
TOON), sem MongoDB, modelo ou rede. Os dados vêm do domínio sintético `tools/KapiLab/Fixtures/kapi-sim/domains/catalogo.json`
(`kapi_sim_catalogo`, que também pode ser semeado com `fixture seed`). Cada exemplo passa pelas mesmas peças do app: o
`data` sai da composição do produto (`LocalAgentToolV2Run`) sobre leituras de `get_query_results`/`get_query_diagnostics`
respondidas por `AgentToolSnapshotReader`, a mensagem sai de `LocalAgentToolResponseV2` com o orçamento e a permissão de TOON do perfil, e o prompt de sistema e a lista de tools são os
do agente local no modo Agente. A resposta final é calculada sobre as linhas que a mensagem realmente carrega: com `cut`, ela
é parcial e diz isso. Quando a pergunta depende de um item que ficou fora do corte, o exemplo segue o `next` da mensagem,
com os argumentos exatos, até a página certa; há também trajetórias de recuperação de `InvalidArguments` (com `field` e
`candidates`), de nome de tool inventado (`UnknownTool`) e de caminho errado em `fields` (`UnknownField`). Todos os exemplos
usam o catálogo `kapibara-tools-v2`: os de consulta chamam `get_results`, `summarize_results` e `get_diagnostics`; os de
metadados, `describe_target`, `find_fields`, `list_names` e `get_indexes`; os de validação, `validate_query` (com o ciclo
issue → `fix` → `valid:true`) e `mongo_reference`; e os de arquivos, `read_file`, `propose_file_edit` e
`create_workspace_file`, sobre um workspace sintético (`ToolFormatWorkspace`) que nunca grava nada. Em `messages`, cada resultado de
tool fica inteiro, como a chamada seguinte o viu; `elided` lista, por índice, os resultados que a sessão compacta no prompt da
resposta final (só os dois últimos ficam inteiros) e o texto que entra no lugar. As leituras v1 dos metadados respondem sobre o
domínio, com o schema inferido pelo `SchemaBuilder` do produto e um banco `kapi_sim_legado` de 240 coleções para a paginação
de `list_names`. Cada linha `kapilab-tool-format-dataset-v2` traz `toolContract`, `messages` (a última é a resposta-alvo), `tools`,
`format`, `reason`, `variant` (`automatic` é a escolha do seletor; `paired` é a mesma pergunta no outro formato), `pair`,
`rows`, `visibleRows`, `cut`, `toolBytes`, `jsonBytes` e `expected` (`number`, `contains`, `all` ou `any`, que aceita uma das formas de dizer que o resultado veio vazio). Com `--profile lite` ou
outro perfil sem TOON, tudo sai em JSON. A saída é determinística para o mesmo domínio.

Sem `--domain`, o dataset junta ao catálogo os domínios `kapi_sim_store`, `kapi_sim_logistics` e `kapi_sim_iot`, com perguntas em
redações variadas, escolhidas por hash do par. `split` diz o lado de cada exemplo:

- `eval`: todo o `kapi_sim_iot` e, no catálogo, um par em cada cinco das tarefas com cinco pares ou mais. Nunca vai para o treino.
- `train`: o resto. Os dois formatos de um par ficam sempre do mesmo lado, e cada tool aparece nos dois lados.
- Limite: os domínios têm a mesma forma e os mesmos tipos de pergunta. A avaliação mede leitura de dados e nomes novos, não tarefas
  novas. Em 32 dos 78 exemplos de `get_results` com linhas do `kapi_sim_iot`, a resposta coincide com a de um exemplo de treino com a
  mesma tarefa e o mesmo número de linhas (contagem e campo ausente, por exemplo, dependem só disso).

`samples tools-bridge` deixa um gerador externo (o professor do treino) conversar com as tools v2: uma requisição JSON por linha no
stdin, uma resposta por linha no stdout. As tools rodam pela composição do produto (`LocalAgentToolV2Run`) sobre o domínio
sintético enviado na requisição; nada consulta o MongoDB nem grava arquivos.

- `{"op":"open","id","domain","collection?","message","tools?","buffer?","files?","execution?","schema?","format?"}` devolve
  `messages` (o prompt do primeiro passo), `tools`, `announced` e `maxToolCalls`. `domain` usa `kapilab-kapi-sim-domain-v1` com um
  banco `kapi_sim_*`; `tools` são as v2 desejadas (padrão: todas as que os dados permitem); `execution` é
  `{status?,errorCode?,errors?,log?,collection?,documents?}`; `format` é `automatic`, `json` ou `toon`.
- `{"op":"call","id","tool","arguments","text?"}` devolve a resposta da tool (`content`, `format`, `reason`, `cut`, `errorCode`),
  `proposed` (o texto completo da proposta ou do arquivo aceito nesta chamada, só para conferência) e `messages`, o prompt do
  passo seguinte. Um nome inventado recebe uma correção; na segunda vez, ou com um nome do v1, a resposta traz `refused`.
- Os argumentos entram no histórico como foram escritos: envie JSON compacto e sem escapar acentos, como o modelo escreve.
- `{"op":"close","id"}` descarta a conversa. Um erro de requisição volta como `{"id","error"}` e não encerra o processo.

`samples tool-formats-export --out-dir <pasta>` grava o dataset para o treino: `train.jsonl`, `eval.jsonl` e `manifest.json` (hashes,
totais e tokenizer). Cada linha `kapilab-tool-format-step-v1` é um passo do modelo:

- `prompt` é exatamente o que a sessão monta naquele passo, com o pedido repetido no fim e os resultados antigos compactados; um
  teste compara os dois. Só `completion` é alvo: não calcule a perda sobre o prompt.
- `reasoning` é `false`: o prompt termina com o bloco de raciocínio vazio e fechado (`<think>\n\n</think>\n\n`).
- Uma chamada errada que o modelo corrige em seguida não vira alvo; fica só no prompt da correção. `skippedSteps` conta essas.
- `--tokenizer-package <pacote>` conta os tokens de cada passo com o template e o tokenizer do pacote, sem inferência. Sem ele,
  `tokens` fica nulo.

Exportação de 22/12/2026 (perfil `ocean-fp16`, tokenizer do Ocean 1.2): treino com 383 exemplos e 776 passos (1.036.958 tokens de
prompt e 14.278 de resposta); avaliação com 112 exemplos e 225 passos. O maior passo tem 6.161 tokens. O maior catálogo de tools do
dataset, com 9 tools, custa 916 tokens. Se o Ocean 2.0 trocar de tokenizer ou template, exporte de novo.

O schema de amostras publicado aqui é local e versionado como `kapilab-synthetic-samples-v1`: a especificação externa
referenciada pela meta (§5.4) não está disponível neste checkout para verificar equivalência campo a campo.

`contract render` usa `AutocompleteContextBuilder` e `ModelPrefix` da IDE para `editor-context-v1`. A opção `local-agent-fim-v0` percorre `AgentContextProvider` e `LocalAgentProvider.RunTurnAsync` com um recorder que captura o `ModelGenerationRequest` real sem inferência; o output tem hashes e medidas, sem prompt/contexto bruto. Selecione explicitamente o laboratório por `--workspace` ou `KAPILAB_WORKSPACE`, inclusive quando a saída for stdout. JSONL vai para stdout por padrão; logs e resumo de execução ficam em stderr. Saídas em arquivo ficam limitadas a `data/lab`, `reports/lab` ou `tmp`. O comando recusa o conjunto cego, links/junctions no caminho de entrada/saída, conteúdo com marcador reservado e padrões conhecidos de segredo.

`contract tokenize` consome JSONL `kapilab-render-v1` e requer `--package` explícito. Valida o pacote pelo `LocalModelCatalog`, seleciona `IModelAdapter` por arquitetura/formato e usa seu `ITokenizer` e `ICompletionPromptBuilder`, os mesmos contratos escolhidos pelo runtime da IDE. O schema `kapilab-tokenized-contract-v2` registra somente hashes de prefixo/sufixo, identidade da família/formato, hashes de `genai_config.json`, `tokenizer.json`, `tokenizer_config.json` e, quando presente, do manifesto do adapter, contexto solicitado/efetivo, teto completion e IDs produzidos pelo adapter. O contexto efetivo usa a fórmula da IDE: mínimo entre orçamento solicitado e `max(64, janela efetiva do pacote - completion efetivo - overhead do prompt)`. Snapshots v1 antigos ainda podem ser lidos; novas comparações diferenciam versão e budgets. A API atual cria o tokenizer GenAI sobre `Model`; por isso o comando inicializa um `Model` com providers limpos e pode carregar/inicializar o decoder mesmo sem executar inferência. Pacote não suportado/incompatível falha; não existe fallback para tokenizer heurístico nem inferência de equivalência entre famílias.

`contract diff` compara snapshots tokenizados por `id`, texto original via hashes, família/formato, hashes dos arquivos de tokenizer/configuração e sequência exata de IDs. A ordem dos registros não importa; faltas, duplicatas, identidade inconsistente, texto diferente, IDs diferentes ou snapshots vazios não passam. Divergência retorna código 11. O diff não contém texto de prompt; registre a origem do orçamento em seus artefatos de rodada e não compare snapshots com budgets distintos como paridade equivalente.

`env` emite `kapilab-env-v2`, inclui o SHA-256 da assembly KapiLab carregada e registra commit/dirty da IDE quando encontra um checkout. Fora de um repositório Git, `ideCommit` e `ideDirty` são `null` (estado desconhecido), não um falso “limpo”. O hash da assembly não substitui o hash do apphost e do conteúdo publicado registrados pelo lock do wrapper.

`npu inventory` enumera os providers/dispositivos expostos pelo ONNX Runtime desta build, sem baixar pacotes ou carregar modelos. A ausência de NPU é resultado explícito com motivo e não transforma a indisponibilidade de CPU/GPU em falha do inventário.

`catalog plans` lê `kapilab-agent-plan-cases-v1` do workspace e avalia até 500 entradas por `AgentModePolicy.Plan`, a política pura usada pela IDE. O snapshot `kapilab-agent-plan-snapshot-v1` identifica `evidenceKind=synthetic-policy-input`, separa grants sintéticos de consentimento persistido e marca `toolInvocationPerformed=false`. A escrita opcional é atômica e não pode sobrescrever o input.

`catalog export --provider <id> --surface <in-process|session-channel>` compõe a registry registrada pela infraestrutura da IDE e exporta schemas/descritores como `kapilab-agent-catalog-v1`, `scope=provider-maximum`. O provider local in-process declara `complete=true` quando cobre todas as tools do modo com descrição e schemas; outras superfícies conservam `complete=false`. A composição de laboratório inclui portas sintéticas para descobrir as tools de contexto/arquivo sem ler o Desktop. Usa LiteDB temporário, sem ler dados locais ou grants, e omite `approve`; não representa o plano de uma sessão autorizada. Na superfície in-process, schemas de entrada e saída são consultados por provider/tool e só são retornados quando a registry confirma a exposição correspondente.

`catalog export-plan --provider <id> --in <arquivo>` produz um snapshot distinto `kapilab-agent-catalog-plan-v1` para exatamente uma entrada `kapilab-agent-catalog-plan-input-v1`. `AgentModePolicy.Plan` avalia modo, permissões e fatos sintéticos; a exportação intersecta `ProductTools` somente com `GetInProcessDescriptors(providerId)`, preservando primeiro a fronteira de descoberta da registry. O snapshot marca `evidenceKind=synthetic-policy-input`, `synthetic=true`, `complete=false`, `toolInvocationPerformed=false` e `grantsVerified=false`; campos anotam estágio, categoria de confirmação, escopo de saída e hashes de schemas. Consentimento no input é somente fato de teste para a política, não autorização persistida nem grant efetivo. A superfície não lê repositório real de permissões, não invoca tools e não substitui `provider-maximum` ou o formato canônico externo.

`catalog invoke --in <arquivo> [--out <relatório>]` compõe `AddKapibaraStudioInfrastructure` com LiteDB temporário e provider fixture para executar até 500 casos por `IAgentRuntime` e pela registry real. A allowlist atual tem dois cenários: `list_connections` permitido pela política metadata-safe e `list_databases` negado sem grant (`PermissionMissing`) antes do handler/driver. A profile associada é sintética (`127.0.0.1:1`); o relatório contém status e decisão de auditoria correlacionados pelo turno, sem resultado bruto, e marca `grantsSupported=false` e `mongoDocumentsAccessed=false`. Um caso só corresponde se status e erro forem exatos e a auditoria terminal confirmar `Succeeded/PolicyAllowed` ou `Denied/PermissionMissing`; auditoria ausente ou divergente reprova o caso e o comando. Inputs fora da allowlist são recusados; não há concessão de grants nem leitura/escrita de documentos Mongo. Isso exercita somente a decisão atual sem grants e não cobre approval, grants positivos, expiração/revogação ou a matriz de referência externa.

Os testes do wrapper são executados com a biblioteca padrão do Python 3:

```powershell
python -m unittest discover -s scripts/lab/tests -v
```

A integração valida 200 casos sintéticos de plano contra o apphost publicado e confere schema, proveniência e bloqueios; não equivale a 200 chamadas reais da registry nem mede gates de produto. Outros testes de subprocesso cobrem `agent replay` e `catalog invoke`; as evidências e limites estão detalhados em `docs/MVP/09-baseline-de-validacao.md`.

`matrix run --in <arquivo> [--out <relatório>]` consome `kapilab-process-matrix-v1` e executa processos em sequência, sem shell, com `argv` separado, cwd no workspace, ambiente herdado filtrado por allowlist e timeouts. Executáveis relativos ficam confinados ao workspace; caminho absoluto requer declaração explícita de executável externo. O relatório é escrito atomicamente. Em fixture Windows, NTSTATUS de crash reconhecido retorna 10, exit comum diferente de zero retorna 1 e timeout/cancelamento/término não confirmado retorna 12, marca `complete=false` e preserva resultados anteriores. Essa fixture não prova crash real da IDE/provider.

As quatro rotas de inferência (`model run autocomplete/chat`, `bench autocomplete/chat`) aceitam `--via-queue` ou `--standalone-gpu` se o plano puder usar GPU; sem modo, a carga GPU falha antes da inicialização nativa. Os modos são mutuamente exclusivos. `--via-queue` exige `KAPILAB_GPU_TOKEN` não vazio e só verifica sua presença: o valor não é persistido nem ecoado. Essa opção não integra ou valida `gpu_queue.ps1`, fila/ledger, janelas, treino ou medição de carga. `bench --matrix` propaga o modo de coordenação a cada processo-filho, mas também não conecta à fila externa. `--standalone-gpu` aguarda a remoção de `tmp/gpu.pause` no workspace e aceita cancelamento.

Dentro do lease GPU, `tmp/kapilab.heartbeat` segue o schema `kapilab-gpu-heartbeat-v1` e é atualizado a cada 30 segundos. Guard exclusivo delimita ownership; encerramento normal remove o heartbeat, e a liberação do guard após crash permite recuperar/substituir o registro stale. Isso comprova somente a coordenação local do KapiLab: não houve inferência com pesos reais, nem validação da fila externa. Validação Linux é manual e permanece fora da meta executável deste chat.

`guidance smoke` requer arquivos UTF-8 de prompt e gramática Lark dentro do workspace (use `--workspace` ou `KAPILAB_WORKSPACE`). Arquivos são limitados a 8192 caracteres para prompt e 65536 para gramática, recusam BOM, links e o conjunto cego. O comando valida o pacote, usa o provider explicitamente selecionado e executa baseline e Lark guidance com o mesmo modelo, prompt tokenizado e limite de saída; o texto gerado nunca é decodificado nem emitido. A rota é identificada como `path=genai-direct`, não como caminho da IDE. A resposta `kapilab-guidance-smoke-v1` inclui `status`, suporte observado, tempos, tokens e `overhead_us_per_token`. `grammar_ok` fica `null`: este checkout não tem verificador independente de conformidade. Falha em `SetGuidance` retorna `status=not_supported` e código 1; geração guiada com zero tokens retorna `status=inconclusive` e código 1, pois não comprova suporte nem ausência dele. Falha nativa durante geração retorna código 5, preservando métricas baseline concluídas; cancelamento retorna código 12 e preserva medições completas. Pacote/provider não disponível produz `status=inconclusive`, `executed=false` e nenhuma medição. Os testes determinísticos validam apenas classificação/contrato; não são prova de smoke real. A aceitação real depende de pacote compatível instalado e execução explícita.

`model validate --strict-kapi` exige `kapibarastudio-model.json` com `schema: "kapilab-kapi-model-v1"` e `contextContract: "editor-context-v1"`. Este é um contrato **local do laboratório**, não o schema externo do exportador. O validador confere tipos, limites e relações de `capabilities`, `agent`, `reasoning`, `generation.agent`, `runtime.minimumGenAi` e SHA-256 do `chat_template.jinja` quando há raciocínio. `minimumGenAi` aceita uma versão semântica de três componentes; uma versão acima da incluída na IDE pode deixar `schemaValid=true` e `ideSupported=false`. O bloco `npu` e versões desconhecidas são recusados neste v1, pois a estrutura externa correspondente não está disponível no checkout. Campos não consumidos não recebem validação nem aprovação implícita.

`model validate --verify-hashes` exige `kapicoder_manifest.json` com `schema: "kapilab-kapicoder-manifest-v1"` e `files: [{"path":"caminho/relativo","sha256":"64 hex"}]`. Verifica, em streaming, **somente os arquivos listados** (`hashScope=manifest-listed-files`); o próprio manifesto não pode se listar. Caminhos absolutos, `..`, barras invertidas, duplicatas, links e junctions são recusados antes de abrir um arquivo referenciado. Sem manifesto ou com schema diferente, `hashesValid=false`; nenhum arquivo é baixado nem modelo carregado. O relatório `kapilab-model-validate-v1` mantém `schemaValid`, `hashesValid` e `ideSupported` separados; opção não pedida aparece ausente. Uma falha de qualquer validação solicitada ou da IDE retorna código 4. A verificação não afirma cobertura de arquivos omitidos nem equivalência com o manifesto externo ainda não versionado aqui.

`model run autocomplete` valida o pacote e então carrega explicitamente um único modelo pelo serviço ONNX e pelo provider de autocomplete da IDE. A entrada usa os mesmos registros FIM/completion do renderer, exige workspace explícito, recusa o conjunto cego e aplica os filtros de privacidade do produto. `--device` diferente de `auto` não permite fallback; o backend efetivo e a ocorrência de fallback automático são reportados. Inferência real CPU local está evidenciada em [evidências locais da Fase 7B](../../docs/MVP/09-baseline-de-validacao.md); GPU permanece sem prova.

Cada registro `kapilab-autocomplete-run-v2` inclui, por padrão, a sugestão já filtrada usada como ghost e seus caracteres/hash; a geração ocorre uma só vez pelo `AiAutocompleteProvider` compartilhado com o Desktop. A saída crua nunca é serializada por padrão. Para retê-la, `--keep-text` exige `--out` e aceita somente a entrada exata `Fixtures/autocomplete-raw-ghost-v1.jsonl` (SHA-256 `9edb16910cf7ed7d908ea2f53740cb364fae70b3d4a722000d4d0d3900dba40d`), escrita atomicamente sob `data/lab`, `reports/lab` ou `tmp`. O caminho de captura aplica o mesmo filtro do produto: se o resultado for recusado, o bruto não é exposto. Isso não valida overlay visual, decorador de latência da UI, GPU ou paridade Python.

`model run chat` aceita até 100 linhas JSONL independentes `{"schema":"kapilab-chat-input-v1","id":"turno-1","message":"Pergunta do usuário"}`. Só esses três campos são permitidos; `id` é ASCII limitado a 128 caracteres e `message` a 8192 caracteres. O comando valida todo o arquivo (até 2 MiB) antes de carregar o modelo, recusa IDs duplicados, segredos e marcadores reservados, e exige workspace explícito. Cada linha gera **uma rodada isolada** pela rota `ILocalAiModelService.StreamAsync(LocalModelRole.Chat)` com `ModelChatPrompt` e formatter Qwen3 reais, sem mensagem system fornecida pelo laboratório, tools, histórico, agente ou MongoDB. Qwen2/DeepSeek com capacidade `Chat` legada não possuem esse formatter e são recusados. A saída JSONL em stdout (`kapilab-chat-event-v1`) contém os chunks reais com texto e medições do chunk final; os chunks são retidos em memória até o filtro de privacidade aprovar a resposta inteira, evitando expor fragmentos de segredo antes da detecção. Não há arquivo de saída nem persistência da mensagem ou resposta. Erro/cancelamento emitem evento sem texto e os códigos 3/4/5/8/12 distinguem entrada/contexto, pacote, provider, privacidade e cancelamento.

`--context-tokens` é opcional em `model run chat`, `bench chat` e `bench chat --matrix`; quando ausente, usa a janela efetiva do pacote, limitada pelo máximo de `AutocompleteSettings`. Quando informado, deve estar entre 64 e o máximo absoluto da configuração; valor acima da janela do pacote é limitado à janela efetiva do modelo. `model run chat` inclui `contextWindowTokens` e `maximumCompletionTokens` nos eventos; o resumo do benchmark registra esses limites efetivos. Esse valor limita a janela entregue ao runtime via `AutocompleteSettings`, mas não comprova paridade com o orçamento calculado pelo tokenizador da IDE nem altera a tokenização da mensagem. `--max-tokens` continua entre 1 e 4096, e o runtime verifica o prompt tokenizado e a reserva de saída contra a janela do modelo. Falta executar sessão com pesos reais para confirmar template, tokenizer, provider, streaming e códigos no hardware alvo.

`bench autocomplete` carrega explicitamente um pacote e mede o provider real da IDE. As chamadas de `--warmup` usam o primeiro registro e ficam fora das estatísticas; cada registro é medido uma vez por `--iterations`. `kapilab-autocomplete-benchmark-sample-v3` inclui latência observada, TTFT e tokens/s reportados pelo runtime por amostra; o relatório `kapilab-autocomplete-benchmark-v5` e o resumo `kapilab-autocomplete-bench-summary-v5` registram as estatísticas, `complete`/`cancelled` e o motivo opcional. O resumo agrega tokens/s com contagem de medições/ausências, mínimo, média e percentis nearest-rank, além do tempo de carga do runtime e `processWorkingSetBytesAfterLoad` (working set do processo inteiro capturado após a carga, não memória exclusiva do modelo nem pico). Ctrl+C durante as amostras conserva medições concluídas, publica o relatório parcial incompleto e retorna código 12. Valores ausentes permanecem nulos; o texto sugerido não é persistido. Uma captura com completion incompleta é classificada `truncated`, `reason=incomplete`; isso não prova que o limite de tokens causou a truncagem. `--out` só aceita `data/lab`, `reports/lab` ou `tmp` no workspace. A execução exige pesos compatíveis e permanece manual; o foco F7B-09/11 passou 65/66 e as suítes completas Cpu/WinML passaram 255/258 cada. O smoke real CPU anterior usou schema v4 e não representa benchmark de corpus nem validação do schema atual v5.

`parity compare` consome um par local de observações `kapilab-parity-observations-v1`, sem executar modelos ou sintetizar tokens/logits. Tokenizer e prompt são comparados exatamente; prompt usa bytes UTF-8 em Base64 para preservar CRLF e escapes. Greedy e teacher exigem um arquivo local `kapilab-parity-tolerances-v1`; seus resultados são marcados `genai-direct`, não como rota IDE. O relatório `kapilab-parity-report-v1` retorna código 11 para divergência e código 6 para evidência inconclusiva e inclui hashes SHA-256 das observações/tolerâncias consumidas. Esses contratos locais habilitam comparação de observações reais, mas não substituem a referência Python nem provam paridade por si sós.

Exemplo mínimo de observação (dados sintéticos apenas para exercitar a CLI):

```json
{
  "schema": "kapilab-parity-observations-v1",
  "level": "tokenizer",
  "expected": { "schema": "kapilab-parity-observation-v1", "tokenIds": [10, 20, 30] },
  "actual": { "schema": "kapilab-parity-observation-v1", "tokenIds": [10, 20, 30] }
}
```

`bench chat` reutiliza a entrada e os limites de `model run chat`, incluindo `--context-tokens`, executa até 5 aquecimentos no primeiro registro fora das amostras e até 10 iterações medidas, com teto de 500 amostras. A variante `--matrix` propaga o limite a cada processo filho. Usa a mesma rota de streaming Qwen3; retém cada resposta somente em memória para verificar privacidade e emite no stdout **apenas métricas e categorias**, sem pergunta ou resposta. Cada amostra (`kapilab-chat-bench-sample-v1`) distingue `valid`, `null`, `refused` (recusa tipada do serviço), `failed` e `truncated` (`IsComplete=false`); o resumo (`kapilab-chat-bench-summary-v1`) inclui a contagem `ignored`, ainda não produzida por esta rota, além de `contextWindowTokens` e `maximumCompletionTokens` efetivos. Tempo observado de ponta a ponta e TTFT informado pelo runtime formam distribuições independentes via `LatencyStatistics`; TTFT ausente permanece nulo, sem substituição por zero. Cancelamento preserva as amostras já medidas no relatório parcial, devolve 12 e encerra a enumeração do runtime. Falha de provider/recusa retorna 5 e saída sensível filtrada retorna 8. Recusa expressa apenas no texto do modelo não é classificada como recusa, pois não há sinal tipado para isso. Não há `--out`, acesso a MongoDB, Python, agente, tools ou modelo externo. Sem pesos reais, resultados de sessão, latência e provider continuam não validados; F7B-13 permanece parcial.

`AgentToolCatalogSnapshot.Export(IAgentToolRegistry, providerId, surface)` extrai o máximo visível pelas APIs públicas de descritores/schemas (`in-process` ou `session-channel`) e produz `kapilab-agent-catalog-v1` com `scope=provider-maximum` e `complete=false`. Não consulta permissões salvas nem infere modo, plano, conexões ou grants. `approve` é omitida porque depende do plano ativo. O exporter aceita a instância da registry fornecida por um host; a chamada `catalog invoke` compõe a infraestrutura real separadamente, como descrito acima. Para in-process, os schemas de entrada e saída são consultados por provider/tool. A registry real retorna schema de saída somente após confirmar que a ferramenta está exposta àquele provider; o schema recebe identidade/versionamento e seu hash entra no snapshot. Implementações antigas da interface mantêm retorno nulo por padrão. O snapshot segue `complete=false` porque representa o máximo do provider, não modo/plano/grants.

`AgentToolCatalogPlanSnapshot.Export` é outra superfície: aceita um único `PlanInput` sintético validado, exige que o provider do caso seja igual ao provider solicitado, executa a política pura e intersecta a lista de `ProductTools` com `GetInProcessDescriptors(providerId)`. Nunca começa pelo catálogo global, nunca inclui tool apenas por estar no plano e nunca amplia exposição da registry. Hashes de schema são SHA-256 UTF-8; `snapshotSha256` cobre o conteúdo serializado sem o próprio hash. O output sempre declara entrada sintética, nenhuma invocação e grants não verificados. Isso não prova a autorização de um turno real e não é comparável ao snapshot `provider-maximum` pelo `catalog check` atual.

`catalog check` compara dois snapshots versionados lidos dentro do workspace selecionado, recusa links e o conjunto cego e retorna código 7 para mudança de catálogo/schema ou schemas ausentes. Mesmo sem drift, o resultado continua explicitamente `complete=false`; a comparação não valida grants nem prova que um plano de turno está autorizado.

`report evaluate` consome `kapilab-gates-v1` (JSON derivado/versionado pelo pipeline externo, com `version`, `source_hash` e `gates` contendo `id`, `owner`, `required`, `metric_id`, `operator` e `threshold`) e evidências locais v1/v2/v3/v4 (identidade de build/pacote/backend/provider, qualificação e métricas). v2/v3/v4 permitem declarar `status=skipped` ou `inconclusive`, sem converter isso em sucesso; v3 adiciona hash SHA-256 do artefato por métrica. v4 mantém `evidence_ref` como caminho relativo do artefato e adiciona `evidence_pointer` separado, interpretado como JSON Pointer RFC 6901. Para v4, o avaliador lê o artefato dentro do limite, calcula o hash e resolve o ponteiro sobre os mesmos bytes; só aceita o gate quando o alvo é número finito e exatamente igual ao valor declarado. Fragmento ausente/inválido, JSON inválido/duplicado, alvo ausente ou valor divergente não aprova. Relatórios v1-v3 mantêm o contrato anterior (`kapilab-report-v3`); evidência v4 produz `kapilab-report-v4`, aceito por `report merge` sob as mesmas verificações de identidade, definições, completude e hashes. Esses contratos são locais e não reivindicam equivalência ao schema externo. O comando não lê YAML nem cria gates. Referências e ponteiros são representados no relatório por hashes, sem copiar caminhos/texto potencialmente sensíveis. Entradas devem estar dentro do workspace e fora do conjunto cego; a CLI limita cada arquivo de configuração a 4 MiB. A saída exige `reports/lab`, `data/lab` ou `tmp`.

O contrato completo e um exemplo estão em [evidence-artifacts-v4.md](evidence-artifacts-v4.md); v3 permanece documentado separadamente em [evidence-artifacts-v3.md](evidence-artifacts-v3.md).

Ausência de gates, métrica, valor ou referência; execução/métrica desqualificada; falha em gate obrigatório; ou artefato incompleto gera resultado não aprovado e código 6. Uma falha em gate opcional fica registrada, mas não reprova gates obrigatórios aprovados. O relatório preserva versão/hash do conjunto de gates e identidade da execução. O avaliador verifica presença/proveniência declarada no artefato, mas não valida os arquivos apontados pelas referências nem substitui avaliadores externos (por exemplo, Exec Match/task success); esses resultados precisam ser exportados pelo dono como evidência versionada.

`report merge` exige pelo menos dois relatórios locais `kapilab-report-v2`/`kapilab-report-v3`/`kapilab-report-v4` dentro do workspace. Rejeita ausência de proveniência, IDs duplicados, diferenças de build/pacote/backend/provider, gate set ou definições/owners; ordena membros por `runId` e preserva cada relatório e gate sem sintetizar métricas. A CLI limita a 1000 entradas, 4 MiB por arquivo e 16 Mi caracteres após decodificação no total; conta texto em streaming antes de carregar o lote, decodifica UTF-8 estritamente nas duas passagens e limita cada leitura materializada ao orçamento restante. A agregação só passa quando todos os membros são qualificados, completos e aprovados; membro skipped/inconclusive não pode passar, e mistura de skipped com outro resultado fica `inconclusive` no resumo (o resultado individual é mantido). A saída usa `kapilab-merged-report-v1`, contrato local restrito, não a implementação completa do schema externo §5.11/§9.4. Os arquivos devem ficar dentro do workspace e não podem sobrescrever nenhuma entrada.

O console ainda está em implementação. A paridade Python do PR 1 está comprovada em 1.300 registros reais + 700 sintéticos, com tokenização do pacote real. Continuam pendentes paridade em 2.000 registros exclusivamente reais, host tokenizer sem carregar decoder, export live de sessão/grants e catálogo canônico externo. Os demais limites e gates mantêm o estado registrado na rastreabilidade.


## Alunos v4 (`editor-context-v2`)

`model validate --strict-kapi` aceita os contratos de contexto que o build serializa (`editor-context-v1` e `editor-context-v2`).
`contract render --contract editor-context-v2` e `model run autocomplete` leem, além do formato v1, `editor.target_fields`
(`[{path, type, item?}]`) e `editor.target` como objeto (`{collection}`), o formato dos registros v4 do repositório de modelos.
`model run autocomplete` resolve o contrato pelos metadados do pacote com `AiContextContractResolver`, como o pipeline da IDE: no v2,
o cabeçalho ganha `TARGET FIELDS` e a sugestão passa por `CompletionOutputProcessor.CloseInnerDelimiters`.
Prova de 08/11/2026: `KapiCoder-Mongo-Small-v4-ONNX-dml-fp16` no DirectML, sem fallback, 40 registros da suíte cursor-in-call.
O texto foi idêntico ao do Python/HF em 39 de 40, com as mesmas métricas (38/40 consistentes, 26/26 com campo certo). O fechamento
interno foi aplicado em 4 casos, e o TTFT mediano foi de 155 ms.

## Agente local com modelo real (`agent run`)

`agent run` executa tarefas `kapilab-agent-task-v1` com o `LocalAgentProvider` da IDE sobre um pacote de agente Qwen3 real, no host de
fixture KapiSim. A composição é a mesma de `catalog invoke --fixture`: infraestrutura da IDE, registry real, grants transitórios de
produção e bancos sintéticos semeados. A diferença é que o turno é dirigido pelo modelo, não por um provider roteirizado.
- Cada tarefa traz `id`, `message`, `database`, `collection` e, opcionalmente: `expectTools`, `forbidTools`, `expectAnswerContains`,
  `timeoutSeconds` (10–900), `reasoningBudgetTokens` e `activeFileText`.
- O relatório `kapilab-agent-run-report-v1` traz, por tarefa: as chamadas de tool (nome, status e código), a resposta final, os tokens
  de raciocínio, as propostas, o tempo, os comandos MongoDB observados e as checagens de aceite. O resumo traz a taxa de aprovação.
- Saída 0 quando todas as tarefas passam; 6 em caso de reprovação.
- `--seeds 1,2,3` repete cada tarefa uma vez por semente (até 10), enviando a semente ao provider da IDE; o resumo traz a taxa de
  aprovação por semente em `bySeed`. Sem a opção, cada tarefa roda uma vez com a aleatoriedade do runtime.
- `--thinking on|off` força o modo de raciocínio em todas as tarefas e `--think-budget <n>` fixa o orçamento por passo (1 a 8192).
  `default` mantém o padrão do pacote e o orçamento da tarefa. Um pacote que sempre raciocina recusa `off`, e a recusa aparece no
  relatório como `LocalReasoningUnavailable`; a opção não contorna o pacote. Um pacote que nunca raciocina
  (`reasoning.supported=false`, como o Nano) roda com `off` ou `default` sem pedido de raciocínio, e o orçamento das tarefas é
  ignorado; o runtime aplica o `disabledGenerationSuffix` em todo passo. `on` ou `--think-budget` saem com erro de uso (2) antes
  de semear o fixture. `--strict-kapi` aceita esse pacote sem a capability `reasoning`, com toggle `hard`, `defaultEnabled=false`
  e o sufixo com `<think>`/`</think>`; a capability junto com `supported=false` é recusada.
- Por execução, o relatório traz `firstAnswerMs` (tempo até a primeira resposta visível, depois do raciocínio), `reasoningBlocks` e
  `reasoningBlocksTruncated`. O resumo traz média e percentil 95 de `firstAnswerMs`, `invalidToolCallTurns` e
  `reasoningBudgetExceededTurns`. São medições de laboratório: não há aquecimento descartado nem comparação com gates.
- `--session-mode` pede a sessão de geração por turno: os passos de um turno reaproveitam o KV do prefixo comum em vez de reprocessar
  o prompt inteiro. Só tem efeito com `--device cpu`; nos demais dispositivos a rodada é idêntica à sem a opção. O laboratório aceita
  pacote ainda não homologado, o produto não. O relatório registra `sessionMode`; para medir o ganho, rode as mesmas tarefas com e sem
  a opção, na mesma máquina ociosa, e compare o tempo por tarefa e as respostas.
- O caso de referência está em `Fixtures/kapi-sim/cases/agent-tasks.json`: 10 tarefas que cobrem as 8 tools de produto, mais uma
  resposta direta sem tool.

```powershell
wsl -d Ubuntu -u root -e systemctl start mongod
dotnet tools/KapiLab/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.KapiLab.dll --workspace . agent run `
  --package C:/IA/models/KapibaraStudio.MongoIA/Repos/KapiCoder-Mongo-Agent/exports/KapiCoder-Mongo-Agent-Qwen3-4B-Thinking-ONNX-dml-fp16 `
  --in tools/KapiLab/Fixtures/kapi-sim/cases/agent-tasks.json --out reports/lab/agent-run/qwen3-4b-thinking-dml.json `
  --device gpu --standalone-gpu --context-tokens 8192
```

O pacote de referência é o Qwen3-4B-Thinking-2507, exportado para ONNX DML fp16 sem ajuste fino (`scripts/export/package_agent.py`
no repositório de modelos). Ele declara raciocínio sempre ligado (`toggle: none`) e janela limitada a 16k.
- Templates desse tipo já abrem `<think>` no prompt. O `LocalAgentProvider` agora começa o passo em raciocínio nesses pacotes; antes, o
  pensamento vazava para a resposta e para o parser de tool calls.
- O resultado mede o modelo base, não um agente treinado para MongoDB.
- `agent run` anexa o buffer ativo como o chip automático da IDE (`AgentAttachmentResolver`, probe de caminhos real e consentimento
  sintético). A aprovação exige que cada tool esperada tenha **sucesso** ao menos uma vez, não só que tenha sido chamada.
  `--task-timeout <s>` sobrepõe o `timeoutSeconds` do arquivo.
- Resultado de 09/11/2026 (DirectML, `--context-tokens 16384 --task-timeout 900`; orçamento de raciocínio do pacote: 4096 por passo
  e 32768 por turno):
  - 9 das 10 tarefas passaram, e 16 das 17 chamadas de tool tiveram sucesso; média de 125 s por tarefa.
  - A falha (`databases`) é do modelo: depois de esgotar o raciocínio, ele degenerou em texto repetido.
  - Com 1024 tokens de raciocínio por passo o modelo não chegava a chamar a tool, e com 180 s por tarefa 7 de 10 estouravam o tempo.

## Benchmark manual do agente (`agent bench`)

`agent bench` usa o mesmo executor de tarefas, o mesmo pacote local e o mesmo fixture KapiSim de `agent run`. Rode somente com ambiente descartável, em máquina local e com autorização para usar o pacote, o dispositivo e o MongoDB sintético. O comando exige `--allow-benchmark`, é recusado no CI e não faz parte do CI ou da release.

```powershell
dotnet tools/KapiLab/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.KapiLab.dll --workspace . agent bench `
  --allow-benchmark --package <pacote-agente> --in <agent-tasks.json> --device cpu `
  --warmup 1 --iterations 5 --seeds 7,11 --out reports/lab/agent-bench.json
```

Cada repetição percorre todas as tarefas e sementes com sessão nova por turno. O padrão é descartar 1 repetição de aquecimento e medir 3; `--warmup` aceita 0 a 10 e `--iterations`, 1 a 20. O modelo pode permanecer carregado entre as repetições. Use `--session-mode` só para comparar a condição experimental de cache por turno em CPU; o relatório informa a condição solicitada, o provider/backend observado e os tokens de prefixo reutilizados quando o runtime os informou.

O relatório `kapilab-agent-bench-report-v1` inclui média e p95 por posto mais próximo do tempo até a primeira resposta visível, contagem de tokens de raciocínio, turnos truncados pelo orçamento e contagens separadas para envelope inválido, ferramenta fora do plano e limite de chamadas. A taxa de tokens por segundo usa a contagem de saída observada em todos os passos e o tempo de parede do turno, que inclui espera por tools; fica ausente se não houve contagem observável. O pico de RAM é o maior working set do processo amostrado a cada 25 ms nas repetições medidas, sem incluir aquecimento ou medir VRAM. O relatório identifica tarefa, resposta, definição do modelo e fixture por SHA-256, sem exportar prompts, respostas brutas, argumentos ou raciocínio. O hash da definição não atesta os bytes de todos os pesos. Uma rodada sintética não aprova os gates de aceite do modelo.

## Avaliação dos formatos de tool (`agent formats`)

`agent formats` roda os exemplos de `samples tool-formats` contra um pacote de agente Qwen3 real e mede se o modelo responde certo.
É medição manual, fora do CI. O turno passa pelo loop do produto: `LocalAgentProvider` e sua sessão montam o prompt, amostram,
tratam raciocínio, interpretam a chamada, aplicam as correções e renderizam as mensagens de tool. Só o lado da tool é simulado:
`get_query_results` e `get_query_diagnostics` respondem a partir da execução sintética do exemplo, com a mesma checagem de argumentos
do handler, e as leituras v1 de uma chamada `kapibara-tools-v2` respondem sobre a aba e o domínio sintéticos do exemplo. Não há
MongoDB, grants nem dados do usuário. No v2, todo caso usa o catálogo `kapibara-tools-v2`, e uma chamada entra no relatório como a
chamada que o modelo fez (o observador `ComposedObserver` do override vê a resposta composta), nunca como as leituras v1. No v1, todos
os exemplos rodam com o catálogo v1: o modelo chama as tools v1, respondidas sobre a mesma execução e a mesma aba.

- `--contract package` segue o que o pacote declara (`agentContract`); `v1` e `v2` fixam o contrato. Assim, o Ocean 1.x pode ser medido
  no v1 (a linha de base do bake-off) e também no v2 sem treino. No v1 só rodam os exemplos `automatic`, porque não há TOON.
- `--split eval` roda só os exemplos que nunca vão para o treino. O bake-off do Ocean 2.0 usa sempre esse filtro.
- `--profile` define o teto de bytes e se TOON é permitido. O plano de perfis do produto depende de pacotes instalados e de memória;
  aqui o contrato, o TOON e o teto são fixados pela avaliação (`LocalAgentToolResultOverride`, nunca usado pelo produto). A preferência
  de formato de cada exemplo (`automatic` ou o par forçado) vai nas configurações, como a escolha do usuário no Studio.
- A resposta final é comparada com o `expected` do exemplo: `contains`, `all` e `any` sem diferenciar maiúsculas; `number` aceita o valor em
  pt-BR (`1.234,56`) ou invariante. Um caminho diferente do de referência pode estar certo e ainda assim reprovar (por exemplo, ler
  todas as páginas para contar, quando o exemplo responde só o que veio na primeira).
- O relatório `kapilab-tool-format-eval-v1` traz, por caso, a resposta, cada chamada (argumentos, status, código, formato, motivo,
  `cut`, se havia `next` e se a chamada seguinte usou exatamente esse `next`), as correções de tool inventada, os deslizes de envelope
  que a sessão normalizou (`normalizations`: cerca de código, `parameters`, texto ou espaço depois da chamada, segundo bloco no
  passo), as chamadas ilegíveis respondidas com exemplo (`invalidFormatCorrections`) e o tempo. O resumo traz a taxa de acerto geral,
  por formato e por tarefa; os pares JSON/TOON (os dois certos, só um, nenhum); `next` oferecido e seguido; recuperação depois de
  erro; turnos com erro; chamadas por caso contra a referência; o total de normalizações e de correções de formato; e o tempo médio.
- Cada caso termina em `--case-timeout` (180 s por padrão); um caso cortado pelo prazo sai com `LabCaseTimeout` e reprovado, mesmo
  com texto parcial. Com `--out`, cada caso terminado também é anexado a `<out>.cases.jsonl`, e o log mostra `n/total`: uma rodada
  interrompida guarda o que já mediu, e `--resume` (com as mesmas opções) roda só o que falta. Um caso que lança exceção reprova com
  `LabCaseException:<tipo>` e a rodada continua.
- O modelo é descarregado e carregado de novo entre os casos, fora do tempo medido. Na primeira rodada completa do Ocean 1.2 (DirectML,
  fp16) o processo crescia de 2,5 a 5 GB por caso até 48 GB, e os casos ficavam cada vez mais lentos até estourar o prazo: o runtime
  ONNX/DirectML retém memória entre gerações de tamanhos diferentes. Com a recarga, o processo volta a cerca de 11 GB depois de cada caso.
- Saída 0 sempre que a rodada termina: é medição, não gate. Os limiares do bake-off são fixados antes da rodada.
- `agent formats-rescore --in <relatório>` pontua de novo as respostas gravadas com as expectativas atuais do dataset, sem carregar
  modelo. Serve para corrigir uma expectativa estreita demais sem repetir horas de GPU. Turnos com erro continuam reprovados, e um caso
  que saiu do dataset mantém a pontuação.
- Linha de base de 22/12/2026, a referência do bake-off: Ocean 1.2, `--split eval`, semente 7, DirectML, contexto 8192, 180 s por
  caso, uma rodada por contrato. O v1 foi interrompido no caso 39 e retomado com `--resume`.

  | | v1 (65 `automatic`) | v2 (os mesmos 65) | v2 (todos os 112) |
  |---|---|---|---|
  | Acertos | 35 (54%) | 38 (58%) | 54 (48%) |
  | Leitura de resultados com `get_results` | 24 de 50 | 24 de 50 | 40 de 97 |
  | Demais tarefas | 11 de 15 | 14 de 15 | 14 de 15 |
  | Estouros de prazo | 9 | 0 | 0 |
  | Tempo médio e p95 por caso | 74 s e 258 s | 21 s e 32 s | 23 s e 39 s |

  - No v2, JSON acertou 33 de 65 e TOON 21 de 47. Nos 47 pares: 13 certos nos dois, 3 só em JSON, 8 só em TOON e 23 em nenhum.
  - Pontos fracos no v2: maior quantidade (2 de 15), soma por categoria (1 de 10), contagem de ativos (1 de 12) e score (3 de 14). O
    `next` foi oferecido 9 vezes e nunca seguido; nem todo caso precisava dele.
  - Ruído: duas rodadas do v2 com a mesma semente deram 56 e 49 acertos nos 96 casos com a mesma pergunta, e 25 casos mudaram de
    resultado. A diferença entre v1 e v2 em acertos (3 casos) está dentro disso; a de prazo e tempo, não.
- Linha de base de 18/12/2026, anterior ao catálogo v2 e à divisão: Ocean 1.2 (`KapiCoder-Ocean-Mongo-ONNX-dml-fp16`), contrato v1, 91 casos `automatic`, semente 7,
  DirectML, contexto 8192, 180 s por caso, com a recarga entre casos.
  - Acertou 50 dos 91 (55%), depois de repontuar com as expectativas corrigidas; a pontuação original deu 36. As 14 diferenças eram
    respostas certas com outra redação ("Long" em vez de "Int64", "Nenhum documento tem o campo" em vez de "não têm").
  - 18 casos estouraram o prazo, quase todos com 10 linhas ou mais. Tempo médio de 77 s por caso, 2 h no total.
  - 84 casos chamaram a tool uma vez e 6 responderam sem chamar; nenhuma chamada falhou.
  - Erros mais comuns do modelo: recusar-se a apontar o maior estoque no que leu (6 de 8 erraram), não somar o estoque por categoria
    (4 de 5) e não nomear os SKUs com `obs` nulo ou vazio (0 de 4).
  - Com a mesma semente, o mesmo caso deu respostas diferentes entre rodadas; uma rodada só tem ruído. É uma medição, não um limiar.
- O teste `ToolFormatEvalTests` reproduz a trajetória de referência de cada exemplo pela sessão real com um modelo roteirizado e
  confere que o prompt de cada passo é exatamente o do dataset.

```powershell
dotnet tools/KapiLab/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.KapiLab.dll --workspace . agent formats `
  --package $env:LOCALAPPDATA/EsilvaSoft/KapibaraStudio/Models/KapiCoder-Ocean-Mongo-ONNX-dml-fp16 `
  --contract package --seed 7 --device gpu --standalone-gpu --context-tokens 8192 --out reports/lab/agent-formats/ocean-1.2-v1.json
```

## Contrato de agente local Qwen3

`contract render --contract local-agent-qwen3-v1` usa `LocalAgentPromptBuilder` e o espelho fixo de renderização GenAI 0.15.2. Entrada JSONL `kapilab-agent-turn-input-v1`, um turno por linha, com `id` único. Exemplo completo (formatado para leitura; grave em uma linha):

```json
{
  "schema": "kapilab-agent-turn-input-v1",
  "id": "example-metadata",
  "synthetic": true,
  "input": {
    "systemPromptExtra": null,
    "userMessage": "Explique os índices da coleção sintética.",
    "authorizedContext": "Coleção: orders; somente metadados autorizados.",
    "attachments": [],
    "tools": [{
      "name": "get_indexes",
      "description": "Read ordinary index metadata for an authorized collection.",
      "inputSchemaJson": "{\"type\":\"object\",\"properties\":{\"collection\":{\"type\":\"string\"}},\"required\":[\"collection\"]}"
    }],
    "history": [],
    "reasoningEnabled": false
  },
  "addGenerationPrompt": true,
  "disabledReasoningSuffix": "<think>\n\n</think>\n\n"
}
```

`history` tem mensagens `{ "role": "user|assistant|tool", "content": "..." }`. Entre turnos, forneça histórico sem raciocínio anterior; durante um passo, preserve as mensagens efetivas capturadas. Anexos usam `AgentContextAttachment`: `kind`, `displayName`, `pathOrName`, `content`, `sizeBytes`, `sha256` (somente sintéticos no laboratório). O sistema permanece pt-BR, os envelopes assistant são texto bruto e o builder reapresenta o usuário após respostas de tool conforme o runtime existente. O fallback espelha a simplificação nativa de schemas antes do template; não aplique o template HF diretamente aos schemas completos. [Contrato e diferença GenAI × HF](../../docs/MVP/contratos/ia-local.md).

A saída `kapilab-render-v1` contém `contract`, `id`, `modelPrefixSha256`, `suffixSha256`. Sem opt-in, não inclui texto nem o input. `--emit-text` exige `--out` em `data/lab`, `reports/lab` ou `tmp` e igualdade com um dos 200 registros sintéticos embutidos/versionados (a declaração `synthetic:true` sozinha não autoriza). Inclui `modelPrefix`, `suffix` vazio e `agentInput` para replay pelo formatter nativo. O exemplo acima pode ser usado para hashes; para exportar texto use `turns.jsonl` verificado:

```powershell
dotnet tools/KapiLab/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.KapiLab.dll --workspace . contract render --contract local-agent-qwen3-v1 --in tools/KapiLab.Tests/Fixtures/local-agent-qwen3-v1/turns.jsonl --emit-text --out reports/lab/parity-local-agent-qwen3/ide-render.jsonl
dotnet tools/KapiLab/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.KapiLab.dll --workspace . contract tokenize --contract local-agent-qwen3-v1 --package <pacote-Qwen3> --in reports/lab/parity-local-agent-qwen3/ide-render.jsonl --context-tokens 8192 --out reports/lab/parity-local-agent-qwen3/ide-tokens.jsonl
python scripts/lab/parity_local_agent_qwen3.py --tokenizer C:/IA/models/KapibaraStudio.MongoIA/BaseRepos/Qwen3-8B --ide-render reports/lab/parity-local-agent-qwen3/ide-render.jsonl --ide-tokens reports/lab/parity-local-agent-qwen3/ide-tokens.jsonl --kapilab tools/KapiLab/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.KapiLab.dll
```

`contract tokenize` usa `Qwen3ChatPromptFormatter.RenderTokens` pelo adapter do pacote. Aceita tanto a saída textual verificada quanto diretamente o JSONL `kapilab-agent-turn-input-v1` original. A entrada direta permite tokenizar trajetórias inéditas sem exportar o texto (a saída contém somente hashes/IDs). Hashes sem input não podem ser reconstruídos. Recusa pacote incompatível, sufixo diferente ou trajetória acima do orçamento; não trunca o histórico. A CLI inicializa o decoder para acessar o tokenizer, porém não gera resposta. `contract diff` compara IDs com o snapshot Python e retorna 11 em divergência. O script gera relatório em `reports/lab/parity-local-agent-qwen3/`; validação não altera goldens, `--generate-fixtures` é autoria explícita. Os testes nativos são opt-in com `KAPI_QWEN3_TOKENIZER_PACKAGE`; testes comuns não carregam pesos.

Pacotes de agente novos declaram `agentContract: "local-agent-qwen3-v1"` e preservam `contextContract: "editor-context-v1"`; `model validate --strict-kapi` recusa contrato ausente/desconhecido no bloco agent. `catalog export` agora inclui a descrição compartilhada, e `catalog check` identifica seu drift. [Contrato de metadata](../../docs/MVP/contratos/ia-local.md), [aceite e limites](../../docs/MVP/09-baseline-de-validacao.md).
