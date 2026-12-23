# Especificação das tools v2 do agente local (Studio 0.16.0 + Kapi Ocean 2.0)

> **Estado: catálogo fechado para a 0.16.0 em 18/12/2026 ([decisões](#decisões-da-0160)), com o envelope e o formato das respostas implementados (17/12/2026).** Já valem a redução estrutural de respostas do catálogo v1 ([Orçamento e redução](#orçamento-e-redução)) e, para pacotes que declaram `agentContract: "local-agent-qwen3-v2"`, o envelope e o formato descritos em [Envelope da mensagem `tool`](#envelope-da-mensagem-tool) e [Formato do `data`](#formato-do-data). Do catálogo v2 estão implementados a base (pacote 1), a leitura do alvo (pacote 2), os resultados (pacote 3), a consulta (pacote 4), os arquivos (pacote 5) e o protocolo (pacote 6) e os dados de treino (pacote 7); os [limiares do bake-off](#limiares-do-bake-off) foram aprovados em 22/12/2026, antes do treino, e falta o orçamento em tokens ([ordem](#ordem-de-implementação)). O catálogo vigente continua em [tools-agentes.md](tools-agentes.md). Esta especificação é a referência para implementar o catálogo v2 e para gerar o dataset de treino do Kapi Ocean 2.0.

## Objetivo

O catálogo v1 foi desenhado para o canal MCP e para o Copilot: saídas de até 256 KiB, escopo explícito por `connectionId` e cadeias de várias chamadas. O agente local tem outra escala, de 3 a 12 chamadas por turno e de 768 a 6.144 bytes por resposta ([perfis](ia-local.md)). Nessa escala, o catálogo v1 gasta chamadas para descobrir o escopo, gasta contexto com escape e campos de controle e não ensina o modelo a se corrigir.

O v2 é treinado junto com o Kapi Ocean 2.0 e otimiza o catálogo para modelos pequenos:

1. **Uma chamada resolve o caso comum.** O escopo padrão é a aba capturada, e uma tool descreve o alvo inteiro.
2. **A saída cabe no orçamento por construção.** O handler recebe o teto de bytes e monta a resposta para ele, sem corte posterior.
3. **A saída é compacta e não tem escape aninhado.** Campos usam o formato `caminho:tipo` do `editor-context-v2`, e documentos são objetos JSON.
4. **Todo erro ensina a correção:** código, dica curta e candidatos válidos.
5. **O modelo pode validar antes de propor.** A validação é local e determinística e nunca executa nada.

## Invariantes preservadas

O v2 muda formato e ergonomia, não autorização. Continuam valendo integralmente:

- Nenhuma tool consulta documentos nem escreve no MongoDB, mesmo com aprovação ([ADR-066](../03-arquitetura-e-invariantes.md)). Documentos, erros e logs vêm só de execuções humanas já capturadas.
- Os [nomes permanentemente recusados](tools-agentes.md#nomes-permanentemente-recusados) continuam sem descriptor, schema ou handler e retornam `UnknownTool` antes de qualquer política ou fonte.
- Permissões, consentimentos, opt-ins individuais, geração do escopo, revalidação após auditoria e a natureza transitória de resultados e diagnósticos seguem o contrato v1. Cada tool v2 declara as permissões que exige (ver [Permissões](#permissões-e-auditoria)).
- Propostas continuam revisáveis, com conflito e Undo. A criação de arquivo continua exigindo opt-in e confirmação por chamada ([arquivos-agentes.md](arquivos-agentes.md)).

## Versionamento e negociação

| Item | v1 (vigente) | v2 (proposto) |
| --- | --- | --- |
| Contrato de prompt | `local-agent-qwen3-v1` | `local-agent-qwen3-v2` (ou o equivalente da família do Ocean 2.0) |
| Catálogo de tools | implícito no contrato | `toolContract: "kapibara-tools-v2"` no bloco `agent` do pacote |
| Descrições | `kapibara-tool-descriptions-v2` | `kapibara-tool-descriptions-v4` |
| Fixtures | `tools/KapiLab.Tests/Fixtures/local-agent-qwen3-v1` | `.../local-agent-qwen3-v2` |

- O Studio escolhe o catálogo pelo pacote carregado. Um pacote sem `toolContract` usa o v1, e o River 1.3 e o Ocean 1.x continuam assim. Um `toolContract` desconhecido torna o pacote indisponível como agente, com motivo `AgentContractUnsupported`, como já acontece com `agentContract`.
- `model validate --strict-kapi` exige `toolContract` conhecido nos pacotes com `agentContract` v2 (`metadata.agent.tool_contract_missing`). Também recusa `kapibara-tools-v2` com mensagens v1 e catálogos desconhecidos (`metadata.agent.tool_contract_unsupported`). O catálogo v2 exige o `agentContract` v2 da família; no produto, a combinação inválida também dá `AgentContractUnsupported`.
- Descrições v4 (22/12/2026): só a de `read_file` mudou em relação à v3. Ela prometia "linhas numeradas", mas a resposta traz as linhas sem número, para `old_text` ser copiado delas. A linha de base do Ocean 1.2 no v2 foi medida com as descrições v3.
- Copilot, Claude e o MCP externo permanecem no v1 no 0.16.0. Adotar o v2 nesses canais é uma decisão separada.
- O catálogo v2 é uma *visão* sobre os mesmos handlers e portas: nenhuma fonte de dados nova é composta em DI.

**Já implementado (18/12/2026): pacote 1, base.** O pacote declara `agent.toolContract` (`AgentToolContracts`, lido por `LocalModelMetadataReader`). `AgentToolCatalogV2` guarda as 12 tools, com descrições v3 em pt-BR e schemas de entrada fechados. Cada tool tem as tools v1 de onde vem (`Sources`) e as que substitui (`Replaces`). Ao modelo vai um schema compacto, sem os limites que só a validação usa. O JSON de tools v2 mantém os acentos sem escape. Com isso, o catálogo inteiro mede 4.272 bytes contra 5.387 do schema completo. A meta de cerca de 1.200 tokens é uma **estimativa** (3,5 a 4 bytes por token), ainda não medida com o tokenizer do Ocean 2.0. Uma tool v2 só é anunciada quando o handler dela existe (`AgentToolCatalogV2.Implemented`) e o plano do turno tem uma das suas fontes. Uma tool v1 sai do catálogo quando alguma tool v2 implementada a substitui, anunciada ou não. Sem os ids de conexão, que o v2 nunca mostra, essa tool v1 não teria como ser chamada (por exemplo, `get_cached_schema` sem `describe_target`). Quando o pacote é v2, a sessão envia o orçamento da resposta (`ToolResultBudgetBytes`, o `MaxToolResultBytes` efetivo do turno). O runtime o repassa ao handler em `AgentInvocationContext.ResultBudgetBytes` e descarta valores fora de 256 a 65.536 bytes. Até o pacote 3 nenhum handler o usa, e o `LocalAgentToolResultFitter` continua como rede de segurança. `list_names` ganhou `skip` para paginar com o `next`.

**Já implementado (18/12/2026): pacote 2, leitura do alvo.** `describe_target`, `find_fields`, `list_names` e `get_indexes` estão em `AgentToolCatalogV2.Implemented`, e um pacote `kapibara-tools-v2` passa a vê-las.

- **Composição sobre o v1.** Elas não são handlers novos no registry: a sessão local compõe cada chamada (`LocalAgentToolV2Run`) a partir de leituras das tools v1 de origem que estão no plano do turno. Cada leitura segue pelo runtime como uma chamada v1 comum, com os mesmos gates, cota, auditoria e revalidação antes da liberação. O modelo recebe uma única resposta v2.
- **Por que não traduzir nos gates.** Assim os gates não precisam traduzir nomes v2: nenhum nome v2 chega ao runtime, e nada além do que o plano permite é lido.
- **Custo visível.** O painel e a auditoria mostram as leituras v1 de fato feitas. Uma chamada consome uma ou mais leituras da cota de tools do turno (`MaximumToolCallsPerTurn`, 100 por padrão): `describe_target` faz até seis. Esse consumo aparece como `ToolCallLimitExceeded` quando o limite é baixo.
- **Orçamento na própria tool.** Cada tool monta a resposta para o orçamento do turno, por itens inteiros. Em `describe_target` saem primeiro os campos menos frequentes, depois os índices. Em `list_names`, o `next` aponta logo depois do último nome mostrado.
- **Tipos dos campos.** Seguem o vocabulário do `editor-context-v2` (`objectid`, `int64`, `decimal128`...), com `[]` depois de um array, os tipos observados unidos por `|` e `?` abaixo de 100% de ocorrência.
- **Prompt coerente com o catálogo.** Com o catálogo v2, o bloco de ferramentas do prompt de sistema da IDE e a instrução do turno nomeiam só as tools anunciadas (`describe_target`, `find_fields`...), e não as fontes v1 substituídas (`get_workspace_context`, `get_cached_schema`...). O v1 continua igual byte a byte.
- **Falta:** informar o tipo das coleções em `list_names` (`view`, `timeseries`), porque a fonte v1 só devolve nomes. As fixtures v2 do contrato também ainda não existem.
- **Medição:** coberto por testes unitários e de sessão, com respostas v1 simuladas. Não foi executado contra o registry real com MongoDB, nem avaliado com modelo.

## Envelope da mensagem `tool`

No v1 o resultado vai como *string* dentro de `result`, e cada documento é outra string de Extended JSON. O modelo acaba vendo `\\\"` em cada aspa. No v2 a mensagem `tool` é um único objeto JSON, com os campos de controle **primeiro**:

```json
{"ok":true,"cut":false,"next":null,"data":{ ... }}
```

```json
{"ok":false,"error":{"code":"UnknownField","hint":"Campo inexistente em loja.pedidos.","candidates":["cliente.email","cliente.emailSecundario"]}}
```

- `ok`: sucesso da tool. `Denied` e `Cancelled` aparecem como `ok:false` com códigos próprios.
- `cut`: `true` quando o handler omitiu itens ou texto para caber no orçamento.
- `next`: argumentos prontos para a página seguinte (por exemplo `{"skip":20}`), ou `null`. O modelo não precisa calcular `skip`.
- `data`: objeto específico da tool. Documentos BSON vão como objetos, sem serializar duas vezes. Tipos sem equivalente JSON (`$oid`, `$date`, `$numberDecimal`, `$binary` etc.) mantêm a forma EJSON. O invariante de preservar BSON vale para o conteúdo, não para o escape. O EJSON relaxado puro perde tipo (`Int64(5)` volta como `Int32`), por isso o `data` usa EJSON canônico ou um relaxado sem perda; a escolha está em aberto (ver [Formato do `data`](#formato-do-data)).
- `error.hint`: no máximo 160 caracteres em pt-BR, dizendo o que fazer a seguir. `error.candidates`: até 5 valores válidos, ordenados por similaridade, sempre dentro do escopo autorizado.

### Formato do `data`

O [estudo de viabilidade de formatos](../../Melhorias/estudo-formato-respostas-tools.md) mediu as alternativas com o tokenizer Qwen3 e recomenda estas regras, já implementadas em `LocalAgentToolResponseV2`:

- **JSON compacto é o padrão:** sem indentação, sem escape de caracteres não ASCII e com documentos como objetos. Só isso reduz de 32% a 76% dos tokens em relação ao v1.
- **Tokens de controle são neutralizados:** `<` e `>` continuam escapados (`\u003C`, `\u003E`), porque o tokenizer transforma `<|im_end|>`, `</tool_response>`, `<tool_call>` e `<think>` escritos nos dados em tokens de controle. A neutralização é explícita e testada, independente do formato.
- **TOON tabular é opcional:** só para dados tabulares (array de objetos com as mesmas chaves e folhas primitivas), acima de um limiar de linhas e com economia maior que o custo da instrução. Só vale para pacotes que declarem o formato depois do bake-off. Qualquer falha cai em JSON compacto.
- CSV, TSV, YAML e Markdown não são usados como formato de dados.

**Como está implementado (17/12/2026):**

- O contrato `local-agent-qwen3-v2` da família Qwen3 usa o mesmo prompt do v1 e só troca as mensagens `tool`. Pacotes v1 recebem as mensagens v1 byte a byte.
- Em `get_query_results`, os documentos capturados (strings de EJSON canônico) viram objetos EJSON canônico. A escolha entre canônico e relaxado sem perda continua em aberto; o canônico é exato e é o que o Studio captura.
- TOON só é permitido no perfil `ocean-fp16` (`AgentModelProfile.AllowsToonToolResults`). Os demais perfis recebem JSON compacto.
- Em **Automático**, TOON é escolhido quando algum array dos dados é tabular com pelo menos 3 linhas e a mensagem TOON fica menor que a JSON. **JSON compacto** nunca usa TOON. **TOON em dados tabulares** usa TOON a partir de 1 linha, ainda só para dados tabulares e no Ocean.
- O TOON segue o subconjunto da spec v4.4 com vírgula como delimitador e sem instrução de formato no prompt: o Ocean 2.0 aprende o formato no treino.
- Falhas sempre vão em JSON: `{"ok":false,"cut":false,"next":null,"error":{"code":"...","hint":"..."}}`. Texto que não é objeto JSON vai como string em `data`.
- `next` traz os argumentos prontos da página seguinte, calculados sobre o que a mensagem de fato mostra (depois do corte, quando houver). Em `get_query_results` ele vale quando `hasMore` é verdadeiro: `{"resultIndex":0,"skip":N}`, mantendo `limit` se a chamada o trouxe. Em `list_databases` e `list_collections`, quando `truncated` é verdadeiro, repete `connectionId` e `database` com o novo `skip`. Nas demais tools e na última página é `null`. Fica `null` também quando o próximo `skip` sairia da faixa do schema.
- `hint` sai de uma tabela por código e por tool, em pt-BR e com até 160 caracteres, dizendo o que fazer a seguir (ver [Erros](#erros)). A correção que a sessão já escreve para a chamada (por exemplo, `target=active_buffer` em `propose_file_edit`) tem precedência sobre a tabela.
- Em `InvalidArguments`, os argumentos são conferidos contra o schema da tool: um campo inexistente volta em `field`, com os campos do schema em `candidates` (os mais parecidos primeiro); um valor fora do tipo ou da faixa volta em `field` e `expected` (por exemplo, `"inteiro de 1 a 100"`); um valor `const` ou `enum` vai em `candidates`. Quando o schema aceita os argumentos, o erro veio do handler (por exemplo, `resultIndex` além dos conjuntos capturados) e só o `hint` explica.
- Um nome de tool que não existe em lugar nenhum do catálogo (inventado pelo modelo) recebe uma única correção por turno: `UnknownTool` com as tools do plano mais parecidas em `candidates`. A chamada não chega ao registry. Uma tool real fora do plano continua encerrando o turno, sem candidatos.
- Quando o erro não cabe no orçamento, saem primeiro `candidates`, `expected` e `field`, depois `hint`; o `code` nunca sai.
- Cada resposta registra o diagnóstico `agent.tool.format` com tool, formato, motivo (`not-allowed`, `user-json`, `not-tabular`, `below-threshold`, `no-savings`, `selected`, `user-toon`, `too-large`, `error` ou `fallback:<tipo>`) e tamanhos, sem conteúdo. Se a renderização v2 falhar, a sessão envia a mensagem v1 e registra o fallback; a tool nunca falha por causa da otimização.

## Orçamento e redução

- **Implementado para o envelope v2:** a mensagem inteira respeita o teto de bytes do perfil. Quando não cabe, o Studio remove itens inteiros do fim dos arrays (o maior primeiro, mantendo ao menos um), marca `cut`, `hasMore` e `truncated`, e escolhe o formato de novo sobre o que sobrou. Se ainda não couber, aplica a redução estrutural do v1 (por exemplo, texto de diagnósticos) e, por fim, devolve `ResultTooLarge`. O orçamento em tokens abaixo ainda não está implementado.
- O handler recebe `ToolBudget { MaxBytes, MaxTokens }` do perfil (`MaxToolResultBytes` e o novo `MaxToolResultTokens`, contado pelo tokenizer do pacote). A resposta, já com envelope, nunca passa desses tetos. Bytes medem mal o custo para o modelo: o mesmo teto de 6.144 bytes vale de cerca de 2.800 a 4.600 tokens conforme o formato.
- A redução acontece no handler, que conhece a semântica da tool: ele escolhe quantos itens cabem, prioriza os campos mais frequentes, encurta exemplos. Itens nunca são cortados ao meio.
- Quando nem o primeiro item cabe, a resposta é `ResultTooLarge`, com `hint` apontando a alternativa (por exemplo, `fields` em `get_results` ou `summarize_results`).
- **Já implementado para o v1 (17/12/2026):** `LocalAgentToolResultFitter` reduz respostas JSON por itens inteiros, marca `truncated`/`hasMore` e devolve `ResultTooLarge` em vez de JSON cortado. No v2 essa rede de segurança continua, mas o handler já entrega a resposta no tamanho certo.

## Escopo implícito

- Sem argumentos de escopo, toda tool de metadados usa a conexão, o banco e a coleção da aba capturada no turno. O contexto do turno já informa esse alvo em texto (por exemplo, `alvo: loja.pedidos`).
- O banco e a coleção da aba só valem como escopo implícito quando o envio de metadados da aba está ligado. Desligado, o modelo informa os nomes, e a conexão continua sendo a da aba, sem aparecer para ele.
- `collection` e `database` são nomes, opcionais, resolvidos na conexão da aba. A conexão não é argumento no v2: o UUID e o nome do perfil não aparecem para o modelo. Nome desconhecido gera um erro com `candidates`.
- Sem aba capturada e sem argumento, a resposta é `NoTarget`, com dica de pedir o alvo ao usuário ou usar `list_names`.

## Formato compacto de campos e índices

Campos seguem a linha `TARGET FIELDS` do `editor-context-v2`, com três marcas a mais:

```
cliente.email:string
itens[].sku:string          ← [] marca elemento de array
total:decimal|double        ← | lista tipos observados, o principal primeiro
cancelamento.motivo:string? ← ? ocorrência < 100%
```

A ordem é por ocorrência decrescente, depois por caminho. Caminhos sensíveis seguem a mesma redação do contexto do agente. `_id` entra, por ser relevante para consultas.

Índices: `nome:{chave:1,chave2:-1} unique sparse ttl=3600 partial(campo1,campo2)`. Índices Atlas Search: `search nome:status queryable [caminhos]`. Valores de filtros parciais e definições completas continuam fora.

## Catálogo v2

| Tool | Substitui no local | Entrada | Permissões |
| --- | --- | --- | --- |
| `describe_target` | `get_workspace_context` + `get_cached_schema` + `get_indexes` + `get_search_indexes` | `{collection?, database?}` | `ReadMetadata`; campos exigem `ReadSchema` e consentimento de schema inferido |
| `find_fields` | — (novo) | `{query, collection?, limit?}` | `ReadSchema` |
| `list_names` | `list_databases` + `list_collections` (e `list_connections`, que sai do v2) | `{kind?: "collections"\|"databases", database?, prefix?, skip?}` | `ReadMetadata` |
| `get_indexes` | `get_indexes` + `get_search_indexes` | `{collection?, kind?: "regular"\|"search"\|"all"}` | `ReadMetadata` |
| `summarize_results` | — (novo) | `{resultIndex?}` | as mesmas de `get_query_results` |
| `get_results` | `get_query_results` | `{resultIndex?, skip?, limit?, fields?: string[]}` | as mesmas de `get_query_results` |
| `get_diagnostics` | `get_query_diagnostics` | `{}` | as mesmas de `get_query_diagnostics` |
| `validate_query` | — (novo) | `{code, collection?}` | `ReadMetadata`; checagem de campos exige `ReadSchema` |
| `mongo_reference` | — (novo) | `{name?, query?}` | nenhuma (conteúdo estático) |
| `read_file` | — (novo) | `{path, startLine?, lines?}` | consentimento de envio de arquivos do workspace |
| `propose_file_edit` | `propose_file_edit` | v1 + `validate?: boolean` (padrão `true`) | igual ao v1 |
| `create_workspace_file` | `create_workspace_file` | igual ao v1 | igual ao v1 |

### Decisões da 0.16.0

Decididas em 18/12/2026. Elas definem o que o Kapi Ocean 2.0 aprende; mudar qualquer uma depois exige gerar o dataset de novo.

- **Catálogo:** as 12 tools da tabela acima formam o `kapibara-tools-v2`. `get_indexes` continua avulsa para quem precisa só dos índices, e `describe_target` também os traz.
- **Uma chamada por passo**, como no v1. O Studio executa só o primeiro bloco `<tool_call>` do passo. `describe_target` cobre o caso que antes exigia várias chamadas.
- **Conexão só da aba capturada.** Nenhuma tool v2 recebe conexão, e nenhum nome ou UUID de perfil vai para o modelo. `list_names` lista bancos e coleções da conexão da aba. Trocar de conexão continua sendo uma ação do usuário.
- **`summarize_results` sem exemplos de valores:** só caminhos, tipos e frequências. Quando o modelo precisa de valores, usa `get_results`, com as permissões de resultados.
**Já implementado (18/12/2026): pacote 3, resultados.** `get_results`, `summarize_results` e `get_diagnostics` entram em `AgentToolCatalogV2.Implemented`, compostas como as do pacote 2 sobre leituras de `get_query_results` e `get_query_diagnostics`. Com elas, um pacote `kapibara-tools-v2` não vê mais nenhuma tool v1 de consulta: `get_query_results` e `get_query_diagnostics` saem do catálogo.

- **Orçamento.** Cada tool mede a mensagem inteira, com o envelope e o `next`, contra o `MaxToolResultBytes` do turno. Por isso a chamada composta não envia `ToolResultBudgetBytes` às leituras v1: elas trazem páginas de até 100 documentos, e a tool decide quanto cabe.
- **`get_results`.** Faz uma leitura por chamada. `fields` projeta em memória, como uma projeção de inclusão do MongoDB, atravessando arrays e mantendo os valores EJSON inteiros. Um caminho que não aparece em nenhum documento de uma leitura completa (`skip` 0 e sem página seguinte) dá `UnknownField`, com os caminhos mais parecidos em `candidates`. Numa página parcial, um caminho ausente não é erro. Um documento que sozinho passa do orçamento dá `ResultTooLarge`, com a dica de usar `fields` ou `summarize_results`. O `next` repete `limit` e `fields`.
- **`summarize_results`.** Lê até 5 páginas de 100 documentos e infere o schema com o `SchemaBuilder` do autocomplete, contando cada documento uma vez (`AddDocumentsAsSample`). Páginas não lidas, campos omitidos pelo orçamento ou schema truncado marcam `cut`. A frequência é arredondada para baixo, e 100% só aparece quando todos os documentos têm o campo.
- **`get_diagnostics`.** Uma leitura. `error` é a primeira linha não vazia do erro, com até 500 caracteres. `tail` guarda as últimas linhas do log que cabem, informa as omitidas em `tailOmitted` e, se nem a última linha couber, mantém o fim dela com "…" no início.
- **Erros.** Sem execução capturada, as três respondem `NoCapturedExecution`. Um `resultIndex` fora dos conjuntos mantém o `InvalidArguments` do handler, com a dica de chamar com `{}`. Os prompts de sistema e de turno citam `summarize_results` para descobrir campos e `get_results` para os documentos.

**Já implementado (18/12/2026): pacote 4, consulta.** `validate_query` e `mongo_reference` entram em `AgentToolCatalogV2.Implemented`, compostas como as demais. Nenhuma das duas executa nada.

- **`validate_query`.** A única leitura é `get_cached_schema` do alvo, e só quando o plano a tem. O alvo vem de `collection`, senão da coleção que o código nomeia (`db.pedidos`, `db.getCollection("pedidos")`, `db.getSiblingDB("x").eventos`, pelo `NamespaceTargetResolver` do autocomplete), senão da aba. Sem schema, a resposta diz por que em `fieldsReason` (`SchemaConsentOff`, `NoCollection` ou o motivo do cache) e confere só sintaxe, nomes e estrutura. Com schema, `target` diz qual coleção foi usada. As issues que não cabem no orçamento saem do fim, contadas em `issuesOmitted`, com `cut`.
- **`mongo_reference`.** Não faz leitura nenhuma e aparece em todo plano v2 com alguma tool. Com `name` (com ou sem `$`), devolve cada uso do nome (`filtro`, `estágio`, `expressão`…), o resumo, as chaves ou a forma do argumento e um exemplo quando o catálogo tem snippet. Com `query`, devolve até 5 linhas `nome: resumo (uso)`. Nome desconhecido dá `UnknownName`, com os operadores e estágios mais parecidos em `candidates`. Sem `name` nem `query`, `InvalidArguments` com a dica do que mandar.
- **Prompt.** Com `validate_query` anunciada, as instruções do turno pedem para conferir as consultas com ela; `mongo_reference` fica só com a descrição da tool. O texto é curto de propósito: acima de 1.600 bytes a sessão troca o prompt da IDE por um curto, sem workspace, arquivo ativo e lista de ferramentas, e o plano de metadados do v2 já chega perto disso (1.559 bytes no dataset). A linha do pacote 3 sobre as tools de resultado saiu do prompt da IDE pelo mesmo motivo; as instruções do turno já dizem isso. Um teste do KapiLab falha se algum exemplo cair no prompt curto.
- **Limite medido do catálogo.** No `mongodb-language.v1.json`, 111 dos 119 operadores de expressão, 14 dos 23 acumuladores e os 11 operadores de janela não têm resumo. Por nome, eles só informam o uso; por `query`, só são achados quando a palavra aparece no próprio nome.

**Já implementado (18/12/2026): pacote 5, arquivos.** `read_file`, `propose_file_edit` e `create_workspace_file` entram em `AgentToolCatalogV2.Implemented`, compostas como as demais. As duas últimas mantêm o nome do v1 com o schema v2; cada proposta e cada arquivo continuam passando pelo runtime e pela revisão do usuário.

- **Leitura nova no runtime.** Nenhuma tool v1 devolvia o conteúdo de um arquivo não anexado. Por isso entrou uma leitura de sessão, `read_workspace_file`, com as mesmas regras do `propose_file_edit` por `path`: pasta capturada no turno, exclusões, consentimento de envio de arquivos do workspace, redação de segredos, 256 KB e `NotText`. O arquivo ativo é lido do buffer, com o consentimento dele e só se o anexo estiver no turno. Essa leitura só entra no plano do agente local, ao lado de um `propose_file_edit` com permissão de arquivos do workspace (`AgentModePolicy`), e o portão de sessão a recusa para outro provedor. Ela nunca é anunciada pelo próprio nome, nem no v1, nem no prompt, nem na exportação do catálogo do KapiLab; é só a fonte de `read_file`. A categoria de confirmação é a de leitura de arquivos (`NativeFileRead`).
- **`read_file`.** Faz uma leitura `read_workspace_file` e devolve `{path, startLine, totalLines, lines}`. As linhas vão como estão, sem número, para que `old_text` possa ser copiado delas; `startLine` numera a primeira. A janela é cortada em linhas inteiras pelo orçamento, com `next` = `{path, startLine}` sempre que o arquivo continua. Uma linha sozinha maior que o orçamento dá `ResultTooLarge`.
- **`propose_file_edit`.** Sem `path` nem `target`, vale a aba anexada quando a sessão permite editá-la; sem aba, a resposta é `InvalidArguments` com a dica de informar `path`. `validate` (padrão `true`) não vai ao v1. A resposta é `{status, added, removed, hunks}`, sem o id interno da proposta. Com `validate`, o código proposto passa por `validate_query` e as `issues` vêm junto com o recibo, e a proposta fica registrada mesmo assim. Só é conferido código: a aba, ou um arquivo `.js`/`.mongodb`. Em uma edição por `path`, o arquivo é lido depois de a proposta ser registrada. Em `EditNotApplicable`, o texto que o modelo pode ler (o buffer anexado, ou o arquivo por `read_workspace_file`) diz o motivo. Se `old_text` aparece mais de uma vez, a dica pede uma linha vizinha. Se não aparece, o trecho mais parecido, com o mesmo número de linhas e até 200 caracteres, vai em `candidates`. Um `path` errado com a aba anexada recebe a dica de omitir `path`. Como no v1, a sessão aceita uma nova tentativa depois de uma recusa; uma segunda recusa encerra as chamadas de tool do turno.
- **`create_workspace_file`.** É a chamada v1; a resposta é `{status, path, bytes}`. `FileAlreadyExists` tem dica para usar `propose_file_edit` com `path`.
- **Prompt.** No v2, a linha de permissões diz que há leitura de arquivos do workspace quando `read_file` é anunciada. O bloco de edição fica curto: sem `path`, vale a aba anexada; para outro arquivo, leia-o com `read_file` antes. A instrução da aba não ensina mais `target=active_buffer`. O v1 continua igual.

**Já implementado (18/12/2026): pacote 6, protocolo.** Vale para pacotes com o contrato de mensagens v2 (`local-agent-qwen3-v2`); o v1 continua igual byte a byte.

- **Tolerância normalizada.** O parser (`LocalAgentToolCallParser`, modo tolerante) aceita:
  - cerca ```` ```json ```` (ou sem linguagem) em linhas próprias em volta do JSON;
  - `parameters` no lugar de `arguments` (os dois juntos continuam inválidos);
  - espaço em branco depois de `</tool_call>`;
  - texto depois de `</tool_call>`, que vira texto visível e fica depois da chamada no histórico;
  - um segundo bloco `<tool_call>` no mesmo passo, descartado junto com o resto do passo (uma chamada por passo).

  Cada normalização é registrada no diagnóstico local (`agent.tool.call`, `normalized | fence,parameters`, sem conteúdo). A auditoria do runtime registra a chamada normalizada como qualquer outra. A normalização não é proteção contra prompt injection: a chamada continua passando pelo plano, pelos gates e pela revisão.
- **Resposta de formato inválido com exemplo.** Uma chamada ilegível recebe, uma vez por turno, `{"ok":false,…,"error":{"code":"InvalidToolCallFormat","hint":…,"expected":{"name":…,"arguments":{…}}}}`. O exemplo é a primeira tool anunciada que não exige argumento ou, sem ela, a primeira com os obrigatórios preenchidos por marcadores do tipo. O exemplo é só o corpo da chamada, sem as tags, porque uma mensagem de tool não pode formar um token de controle do chat. Sem tools no passo, a dica pede resposta em texto. Uma segunda chamada ilegível encerra o turno, como no v1.
- **Compactação do histórico.** No prompt de cada passo, todo resultado de tool mais antigo que os dois últimos vira `{"ok":true,"elided":true,"tool":"get_results"}`. O `ok` vem do resultado original e `tool` vem da chamada que o pediu, quando ela existe (`LocalAgentPromptBuilder.CompactToolHistory`). O histórico guardado não muda, e a regra é determinística. O custo é que a reutilização de prefixo do KV deixa de valer a partir do primeiro resultado compactado. A compactação também alcança resultados de turnos anteriores da conversa.
- **Dataset.** Nenhum exemplo ensina envelope errado. Em `messages`, cada resultado fica inteiro, como a chamada seguinte o viu. O campo `elided` lista o que a sessão compacta no prompt da resposta final. No lote atual, só as duas trajetórias de três páginas de `get_results` têm compactação: a primeira página, na resposta final. A avaliação conta normalizações e correções de formato por caso.
- **Medição:** testes unitários, de sessão e do KapiLab com modelo roteirizado. A frequência real desses deslizes no Ocean 1.2 e no 2.0 ainda não foi medida.

- **Descrições v3 em pt-BR**, numa fonte única, alinhadas ao prompt e às respostas.
- **EJSON canônico** no `data`, como o Studio captura.
- **Orçamento em bytes** (`MaxToolResultBytes` do perfil). `MaxToolResultTokens` fica fora da 0.16.0; o KapiLab mede os tokens de cada exemplo com o tokenizer do pacote e descarta o que não cabe na janela.
- **Entram também no protocolo:** a tolerância normalizada, a resposta de formato inválido com exemplo mínimo e a compactação do histórico, porque mudam o prompt que o modelo vê. A geração restrita fica fora da 0.16.0.

### `describe_target`

Responde em uma chamada a pergunta mais comum: "que coleção é esta e como ela é?". Lê só o snapshot da aba, o cache de schema (modo Peek, sem amostragem) e os índices.

```json
{"ok":true,"cut":true,"next":null,"data":{"target":"loja.pedidos","schema":"sampled","stale":false,"sample":200,
 "fields":["_id:objectid","cliente.email:string","status:string","itens[].sku:string","total:decimal128","criadoEm:date"],
 "fieldsOmitted":41,"indexes":["_id_:{_id:1}","cliente.email_1:{cliente.email:1} unique"],
 "activeFile":{"name":"pedidos.js","editable":true}}}
```

Sem consentimento de schema, `fields` vem `null`, com `fieldsReason:"SchemaConsentOff"`. O modelo deve pedir um exemplo autorizado, e não inventar campos. A redução por orçamento corta primeiro os campos de menor ocorrência e depois os índices, informando `fieldsOmitted` e `indexesOmitted`.

### `find_fields`

Busca aproximada por segmento de caminho no schema em cache, sem acentos e sem diferenciar maiúsculas: "email" encontra `cliente.email` e `contato.emailAlternativo`. Devolve até `limit` campos (padrão 10) no formato compacto. É bem mais barata que trazer o schema inteiro quando a coleção tem centenas de campos.

### `list_names`

Uma tool, duas listas, sempre na conexão da aba. O padrão é `kind:"collections"` do banco da aba. Paginação por `next` e filtro opcional por `prefix`, aplicado a cada página da lista autorizada. Uma página pode vir vazia com `next`. Coleções informam o tipo só quando não é a padrão (`view`, `timeseries`); isso ainda não está implementado.

### `summarize_results`

Resume a execução humana capturada sem mandar os documentos:

```json
{"ok":true,"cut":false,"next":null,"data":{"docs":37,"sourceCut":false,
 "fields":["status:string 100%","total:decimal128 100%","cupom:string? 12%"]}}
```

- Atende ao objetivo real da instrução atual ("descobrir os caminhos exatos") com muito menos bytes que `get_results`.
- Na 0.16.0 a tool não envia exemplos de valores (`ex=`): só nomes, tipos e frequências derivados dos documentos. Ela continua exigindo o consentimento `MongoDocuments`, porque a fonte são documentos.
- Sem execução capturada, a resposta é `NoCapturedExecution` (no v1 é `available:false`), com dica de pedir ao usuário que execute a consulta.

### `get_results`

Lê documentos da execução capturada, paginados só em memória:

- `fields` projeta caminhos em memória antes de medir o orçamento, de modo que um documento grande ainda cabe quando o modelo pede só o que precisa.
- Sem `limit`, o handler escolhe quantos documentos cabem. Com `limit`, o valor vale como teto.
- `next` traz `{"resultIndex":0,"skip":N}` quando há mais documentos.
- `executionId` e `tabId` saem da resposta ao modelo. Continuam na auditoria e na revalidação.

### `get_diagnostics`

`{status, code, error, tail}`: `error` traz a primeira linha da mensagem de erro, e `tail` as últimas linhas de mensagens dentro do orçamento, porque o erro costuma estar no fim. A sanitização e o teto por campo do v1 se mantêm.

### `validate_query`

Validação local e determinística de um trecho de código, **sem executar nada**: não usa Jint, nem driver, nem `explain`. Usa as mesmas peças do autocomplete (`LocalAgentQueryValidator`), então o agente e o editor leem uma posição do mesmo jeito. Aceita uma chamada completa (`db.pedidos.find(...)`, `aggregate([...])`), um pipeline solto (`[...]`) ou um filtro solto (`{...}`). Fontes e `kind` das issues:

- **Sintaxe:** `TolerantParser`. `MissingClose`, `Unterminated` e `SkippedTokens` viram issues. Uma chave pontuada sem aspas (`cliente.email: 1`) vira `UnquotedPath`, com o caminho entre aspas como `fix`. O `DottedKeyRecovery` do parser não é usado, porque ele marca também todo acesso a membro (`db.pedidos`).
- **Operadores e estágios:** `ShapeWalker` diz o que uma chave pode ser na sua posição, e `mongodb-language.v1.json` diz se o nome existe. Um nome que o catálogo não conhece dá `UnknownOperator`; numa posição de estágio, um nome que não é estágio dá `UnknownStage`. O `fix` só aparece quando o nome mais próximo está a uma distância pequena, como `$regexp` → `$regex`. Wrappers de Extended JSON (`$oid`, `$date`, `$numberDecimal`…) dão `ExtendedJson`, com o construtor do shell como `fix`.
- **Campos (`UnknownField`):** o schema em cache do alvo, só quando ele existe e a posição é de campo: chaves de filtro, `$sort` e chaves de índice, e referências `"$campo"` em expressões do pipeline. Cada estágio vê os campos que os anteriores deixaram (`PipelineStageReader` e `PipelineInfo`): depois de `$group`, só `_id` e os acumuladores. Campos dentro de `$lookup`, `$facet`, `$unionWith` e `$graphLookup` não são conferidos, porque podem ser de outra coleção. Um campo cujo pai não tem filhos conhecidos (calculado, ou um array vindo de `$lookup`) também não.
- **Estrutura:** `OneKeyPerStage` (dois estágios no mesmo objeto), `StageOrder` (`$out`/`$merge` fora do fim; `$geoNear`, `$search`, `$searchMeta`, `$vectorSearch`, `$collStats`, `$indexStats`, `$documents` e `$changeStream` fora do início) e `GroupWithoutId`.

```json
{"ok":true,"cut":false,"next":null,"data":{"valid":false,"target":"loja.pedidos","issues":[
 {"at":"3:15","kind":"UnknownField","msg":"cliente.emial","fix":"cliente.email"},
 {"at":"5:9","kind":"UnknownOperator","msg":"$regexp","fix":"$regex"}]}}
```

`valid:true` não afirma que a consulta está correta nem que é eficiente: só que não houve problema detectável localmente. Sem `target`, os campos não foram conferidos (`fieldsReason`).

### `mongo_reference`

Referência offline extraída do catálogo de linguagem: com `name` (`"$lookup"`), devolve resumo, parâmetros e snippet; com `query` (`"agrupar por mês"`), devolve até 5 nomes com uma linha cada. O conteúdo é estático e não toca dados. Serve para reduzir operadores inventados.

### `read_file`

Lê um arquivo de texto do workspace dentro do orçamento, a partir de `startLine`. Respeita `AgentWorkspaceExclusions`, o consentimento de envio de arquivos do workspace, a pasta capturada no turno e os limites `FileTooLarge`/`NotText` do contrato de propostas. Resolve uma lacuna do v1: `propose_file_edit` com `path` exige um `old_text` exato, mas o modelo não tinha como ler o arquivo se ele não estivesse anexado. A leitura do runtime por trás dela é `read_workspace_file`, que nunca é anunciada.

```json
{"ok":true,"cut":false,"next":null,"data":{"path":"scripts/relatorio.js","startLine":1,"totalLines":4,
 "lines":["// Pedidos pagos mais recentes","db.pedidos.find({ status: \"pago\" })","  .sort({ criadoEm: -1 })","  .limit(10)"]}}
```

### `propose_file_edit`

Semântica do v1, com três ajustes:

- `target` passa a ser opcional: quando a aba está anexada e editável e não há `path`, o padrão é `active_buffer`. Isso elimina o erro mais comum dos modelos pequenos, hoje corrigido por dica em `LocalAgentSession`.
- Com `validate:true` (padrão), o resultado inclui as `issues` de `validate_query` aplicadas ao conteúdo proposto. A proposta é registrada mesmo assim: a revisão continua sendo humana.
- Em `EditNotApplicable`, o trecho mais parecido com `old_text` (até 200 caracteres) vem em `candidates` para o modelo corrigir em uma chamada. Quando `old_text` aparece mais de uma vez, a dica pede uma linha vizinha.

## Erros

| Código | Quando | `hint` / `candidates` |
| --- | --- | --- |
| `NoTarget` | sem aba capturada nem argumento de escopo | pedir o alvo ou usar `list_names` |
| `UnknownCollection`, `UnknownDatabase` | nome fora do escopo autorizado ou inexistente | nomes autorizados mais próximos |
| `UnknownField` | `fields`/`find_fields` sem correspondência | caminhos mais próximos |
| `NoCapturedExecution` | nenhuma execução humana concluída na aba | pedir que o usuário execute a consulta |
| `ResultTooLarge` | nem um item cabe no orçamento | usar `fields`, `summarize_results` ou `find_fields` |
| `InvalidArguments` | argumento fora do schema | `field` com o argumento inválido e `expected` com a forma correta |
| `EditNotApplicable` | `old_text` não encontrado | trecho mais parecido |
| `PermissionDenied` | permissão ou consentimento desligado | nome da opção em **Permissões** que o usuário precisa habilitar |
| `UnknownTool` | nome fora do catálogo ou recusado | sem candidatos para nomes recusados |

Os códigos de proposta e de criação de arquivo do v1 (`ProposalErrors`, contrato de arquivos) continuam valendo, agora com `hint`.

## Protocolo de chamadas

- **Envelope:** Hermes `<tool_call>{"name":...,"arguments":{...}}</tool_call>`, como no v1.
- **Uma chamada por passo** ([decisões](#decisões-da-0160)): o Studio executa o primeiro bloco `<tool_call>` do passo, como no v1. Várias chamadas por passo ficam para depois da 0.16.0.
- **Tolerância normalizada e registrada:** cerca de código ```` ```json ```` dentro do envelope, `parameters` no lugar de `arguments` e espaço em branco depois do fechamento são aceitos e registrados como normalização no diagnóstico local. Texto depois de `</tool_call>` passa a ser texto visível, e não erro; um segundo bloco no mesmo passo é descartado.
- **Geração restrita (spike, fora da 0.16.0):** verificar se a versão do ONNX Runtime GenAI usada pelo Studio oferece geração guiada por JSON Schema/gramática nos provedores DirectML e CPU. Se oferecer, o envelope e os argumentos passam a ser restritos ao catálogo do turno, e `InvalidToolCallFormat` deixa de ocorrer por construção. Sem esse suporte, vale a tolerância acima.
- **Resposta de formato inválido:** passa a incluir, em `expected`, um exemplo mínimo válido com uma tool do plano (sem as tags), em vez de só `{"error":"InvalidToolCallFormat"}`.

## Contexto e histórico

- Os schemas do catálogo v2 inteiro devem custar no máximo cerca de 1.200 tokens, medidos com o tokenizer do Ocean 2.0 e verificados no KapiLab.
- Perfis com janela menor recebem um subconjunto por intenção do turno: explicar, escrever consulta ou editar arquivo. O plano do turno já limita as tools, e a seleção por intenção só estreita esse plano.
- Resultados de tools mais antigos que os dois últimos são compactados no prompt para `{"ok":true,"elided":true,"tool":"get_results"}` (`ok:false` quando o resultado era um erro), liberando contexto para os passos seguintes. A compactação é determinística, coberta por testes, e o dataset registra em `elided` onde ela acontece; as fixtures v2 do contrato ainda não existem.

## Permissões e auditoria

- A janela de permissões lista as tools v2 quando o pacote carregado declara `kapibara-tools-v2`. A disponibilidade usa a mesma política do turno.
- **Permissões derivadas (decidido no pacote 1, 18/12/2026):** `EnabledReadTools` continua com os nomes v1 e não há migração de configurações. Uma tool v2 só é anunciada quando o plano do turno, montado pela mesma `AgentModePolicy` dos outros canais, já tem uma das suas tools v1 de origem. Por exemplo, `get_results` e `summarize_results` dependem de `get_query_results`. Sem fonte, só `mongo_reference` aparece, e apenas em um plano com alguma tool. Assim nada novo é habilitado, e resultados e diagnósticos continuam começando desmarcados. Isso substitui a proposta anterior de gravar os nomes v2 em `EnabledReadTools`. Um único conjunto de chaves serve os três canais e evita duas listas a sincronizar. A janela de permissões continua mostrando as chaves v1.
- **Composição na sessão (decidido no pacote 2, 18/12/2026):** uma chamada v2 nunca chega ao runtime com nome v2. A sessão local a executa como leituras das tools v1 de origem que estão no plano. Os gates (`AgentToolCatalog`, `AgentToolSessionGate`), a cota e a auditoria continuam vendo só nomes v1, e a auditoria registra cada leitura com a permissão da fonte.
- `validate_query`, `mongo_reference` e `find_fields` não trazem dados novos em relação às fontes que já usam. Mesmo assim, entram na auditoria com a classificação da fonte mais sensível consultada.

## Dataset e avaliação (KapiLab)

Fixtures `local-agent-qwen3-v2`, geradas pelos handlers reais sobre os bancos sintéticos do `kapi-sim`, nunca escritas à mão. Cobertura mínima por tool:

- sucesso com escopo implícito e com escopo explícito;
- redução por orçamento (`cut:true`), seguida de `next`;
- cada código de erro, com uma trajetória de recuperação que use `hint`/`candidates`;
- ciclo `validate_query` → correção → `propose_file_edit` sem issues;
- várias chamadas num passo;
- recusa de nomes permanentemente recusados e de conteúdo de dados que tente dar instruções;
- a mesma pergunta respondida com o `data` em JSON compacto e em TOON, nos volumes em torno do limiar, com tipos BSON variados e perguntas que exigem raciocínio sobre a tabela (requisitos completos no [estudo](../../Melhorias/estudo-formato-respostas-tools.md#18-retreinamento-do-ocean-20-requisitos-do-dataset));
- falta de consentimento, em que o modelo pede ao usuário em vez de contornar.

**Já implementado (17/12/2026): dataset de formatos.** `kapilab samples tool-formats` ([KapiLab](../../../tools/KapiLab/README.md)) gera, sobre o domínio sintético `kapi_sim_catalogo`, exemplos de `get_query_results` e `get_query_diagnostics` com o leitor de snapshot e o renderizador v2 de produção, no orçamento do perfil escolhido. No Ocean, o lote atual tem 161 exemplos:

- 57 tabulares que o seletor manda em TOON, cada um com o par em JSON, e 16 abaixo do limiar em JSON, cada um com o par em TOON;
- volumes 0, 1, 2, 3, 5, 10, 20 e 50, com corte (`cut:true`) e resposta parcial quando a página não cabe;
- tipos BSON (`Decimal128`, `Int64`, `Double` inteiro, `null` contra `""` contra ausente, strings com cara de número ou booleano, datas, `ObjectId`, binário e UUID);
- pedidos heterogêneos e aninhados só em JSON;
- comentários com tentativa de injeção, que chegam neutralizados e são tratados como dados;
- `ResultTooLarge`, execução ausente, diagnóstico de consulta com erro e recuperação de `InvalidArguments`.

Com `next` e `hint`/`candidates` implementados (18/12/2026), o lote do Ocean passou a 167 exemplos e ganhou trajetórias de várias chamadas:

- busca de um item que ficou fora do corte: o modelo segue o `next` da mensagem, com os argumentos exatos, até a página que tem o item. No par JSON/TOON a mesma pergunta pode precisar de duas chamadas em JSON e de uma em TOON;
- leitura até o fim: `next` é seguido até ficar `null`;
- argumento inexistente (`{"page":2}`), com `field` e `candidates`, seguido da chamada certa com `skip`;
- nome de tool inventado (`get_results`), com `UnknownTool` e `candidates`, seguido da tool certa;
- `resultIndex` fora dos conjuntos, com o `hint`, seguido de `{}`.

Com o pacote 7 (22/12/2026), o lote do Ocean passou a 495 exemplos em quatro domínios (`kapi_sim_catalogo`, `kapi_sim_store`, `kapi_sim_logistics` e `kapi_sim_iot`), com redações variadas e um campo `split`: 383 de treino e 112 de avaliação. O `kapi_sim_iot` inteiro fica fora do treino. `kapilab samples tool-formats-export` grava um par prompt/completion por passo, com o prompt idêntico ao da sessão, e conta tokens com o tokenizer de um pacote. Regras da divisão, seus limites e as contagens estão no [KapiLab](../../../tools/KapiLab/README.md).

Com o pacote 6 (18/12/2026), o lote continuou com 210 exemplos e cada registro ganhou `elided`: o que a sessão compacta no prompt da resposta final. Com o pacote 5, o lote do Ocean passou a ter 210 exemplos: 174 de resultados, 22 de metadados, 7 de consulta e 7 de arquivos. Os de arquivos rodam sobre um workspace sintético do KapiLab (`ToolFormatWorkspace`), que responde às leituras com a mesma redação, aplicação de edições e diff do produto. Eles cobrem: ler um arquivo não anexado e propor com o `old_text` copiado da linha lida; propor na aba sem `target`; corrigir um `EditNotApplicable` com o trecho de `candidates`; o ciclo `validate_query` → correção → `propose_file_edit` sem issues; criar um arquivo; cair numa proposta quando o arquivo já existe; e um `.env` nas exclusões. Esses exemplos têm o plano de um turno que propõe com revisão e a aba anexada como o Studio anexa. A avaliação os reproduz com a mesma requisição. Com o pacote 4, o lote do Ocean tinha 203 exemplos, todos no catálogo v2 (`toolContract` `kapibara-tools-v2`): 174 de resultados, 22 de metadados e 7 de consulta. Os de consulta cobrem um campo e um operador errados corrigidos pelo `fix` de `validate_query` (a segunda chamada aplica o `fix` e volta `valid:true`), uma consulta certa de primeira, uma conferência sem o consentimento de schema (a resposta avisa que os campos não foram conferidos) e `mongo_reference` por nome, por descrição e com um nome errado refeito pelo primeiro candidato. Com o pacote 3, todos os exemplos passaram ao catálogo v2. Os de consulta passaram de `get_query_results` e `get_query_diagnostics` a `get_results` e `get_diagnostics`, e ganharam sete exemplos novos: dois de `summarize_results` (campos opcionais e tipo de um campo), `fields` que faz 50 produtos caberem numa mensagem, um caminho errado em `fields` refeito com o candidato e o fim do log de um script que falhou no meio. O `ResultTooLarge` de um anexo grande passou a ser um erro com dica, e não mais um corte. Cada chamada v2 passa pela composição do produto (`LocalAgentToolV2Run`), com as leituras v1 respondidas sobre o domínio sintético: o schema sai do inferidor do próprio produto, e um segundo banco (`kapi_sim_legado`, 240 coleções) força a paginação de `list_names`. Os exemplos cobrem:

- campos e tipos (`describe_target`) e índices (`get_indexes`) de cada coleção, tipo de um campo, campos array;
- `find_fields` com acento e caixa trocados e campo inexistente (`UnknownField`);
- `list_names` de coleções, de bancos e com prefixo, seguindo o `next` até a página que tem os nomes;
- coleção e banco errados (`UnknownCollection`, `UnknownDatabase`), refeitos com o primeiro candidato;
- aba sem alvo (`NoTarget`, a resposta pede o alvo ao usuário) e schema sem consentimento (`SchemaConsentOff`, a resposta usa só os índices e pede um exemplo).

Ainda dependem dos handlers v2: várias chamadas num passo e os `candidates` de conexão. Sem a permissão de resultados, as tools de resultado nem são anunciadas; falta um exemplo em que o modelo responde sem elas.

Métricas do bake-off, sempre comparadas ao Ocean 1.x no catálogo v1 com o mesmo conjunto de casos:

- taxa de sucesso da tarefa;
- chamadas por tarefa;
- taxa de `InvalidToolCallFormat`;
- taxa de erros recuperados;
- bytes de tool por turno;
- latência por turno.

Os limiares de aceite são definidos antes da rodada, com pacote, equipamento e orçamento fixados ([fases](../fases/README.md)).

**Já implementado (18/12/2026): avaliação no KapiLab.** `kapilab agent formats` ([KapiLab](../../../tools/KapiLab/README.md#avaliação-dos-formatos-de-tool-agent-formats)) roda os exemplos do dataset contra um pacote real, pelo loop de agente do produto, com as tools de consulta simuladas sobre a execução sintética. Mede acerto por formato e por tarefa, pares JSON/TOON, `next` seguido, recuperação de erros, chamadas por caso e tempo. `--contract v1` dá a linha de base do Ocean 1.x no catálogo v1 com os mesmos casos. O dataset também passou a reanexar o pedido do usuário depois da última mensagem de tool, como a sessão faz; um teste confere que cada passo de cada exemplo é exatamente o prompt que a sessão monta. Primeira linha de base (18/12/2026): Ocean 1.2 no v1 acertou 50 dos 91 casos `automatic` (55%), com 18 estouros de prazo; condições e erros mais comuns no [KapiLab](../../../tools/KapiLab/README.md#avaliação-dos-formatos-de-tool-agent-formats). A linha de base que vale para o bake-off é a de 22/12/2026, nos exemplos `eval`: 35 de 65 no v1, 38 dos mesmos 65 no v2 e 54 de 112 no v2 completo. A de 18/12 é anterior ao pacote 3, quando os casos de consulta ainda eram v1. Com `--contract v1` todos os exemplos rodam com o catálogo v1, inclusive os de metadados e os de `summarize_results`: o modelo chama as tools v1, respondidas sobre a mesma execução e a mesma aba sintéticas. No v2, uma chamada é pontuada como a chamada que o modelo fez, e não como as leituras v1 que a compõem.

### Limiares do bake-off

**Aprovados pelo mantenedor em 22/12/2026, antes do treino do Ocean 2.0.** Os valores não mudam depois do treino. São julgamentos sobre a linha de base do Ocean 1.2, não resultados medidos. Condições: `agent formats --contract v2 --split eval`, 112 casos, três rodadas (sementes 7, 11 e 23), DirectML, contexto 8192, 180 s por caso, no equipamento da linha de base. Vale a média das três rodadas, porque uma só variou 7 pontos com a mesma semente.

| Critério | Ocean 1.2 no v2 (uma rodada) | Limiar para o Ocean 2.0 |
|---|---|---|
| Acerto geral | 48% (54 de 112) | pelo menos 75%, e nenhuma rodada abaixo de 70% |
| Leitura de resultados (`get_results`) | 41% (40 de 97) | pelo menos 70% |
| Demais tarefas | 14 de 15 | pelo menos 13 de 15 em cada rodada |
| TOON contra JSON, nos 47 pares | TOON 21, JSON 16 | TOON no máximo 5 pontos abaixo do JSON; senão, o pacote sai só com JSON |
| Turnos com erro ou estouro de prazo | 0% | no máximo 1% |
| Chamadas em formato inválido | 0 | no máximo 1% dos casos |
| Tempo p95 por caso | 39 s | no máximo 45 s |

O acerto geral e o de leitura ficam bem acima do v1 (54% em 65 casos), então cumpri-los também cumpre a exigência de não ser pior que o Ocean 1.x. `next` seguido e recuperação de erro são só reportados: há poucos casos na avaliação para um limiar.

## Ordem de implementação

Cada pacote fecha com handlers, testes, fixtures v2 e exemplos no dataset do KapiLab:

1. **Base:** negociação `toolContract: "kapibara-tools-v2"`, `ToolBudget` nos handlers, descrições v3 em pt-BR e permissões v2 derivadas do plano v1. O v1 continua intacto. Feito em 18/12/2026; veja [Versionamento e negociação](#versionamento-e-negociação).
2. **Leitura do alvo:** `describe_target`, `get_indexes`, `list_names` e `find_fields`, com escopo implícito e `NoTarget`/`UnknownCollection`/`UnknownDatabase` com candidatos. Feito em 18/12/2026; veja [Versionamento e negociação](#versionamento-e-negociação).
3. **Resultados:** `get_results` com `fields`, `summarize_results` e `get_diagnostics` com `tail`, e `NoCapturedExecution`. Feito em 18/12/2026; veja [Versionamento e negociação](#versionamento-e-negociação).
4. **Consulta:** `validate_query` e `mongo_reference` sobre o lexer, o parser e o catálogo de linguagem do autocomplete. Feito em 18/12/2026; veja [Versionamento e negociação](#versionamento-e-negociação).
5. **Arquivos:** `read_file`, `propose_file_edit` com `target` padrão, `validate` e o trecho mais próximo em `EditNotApplicable`, e `create_workspace_file`. Feito em 18/12/2026; veja [Versionamento e negociação](#versionamento-e-negociação).
6. **Protocolo:** tolerância normalizada, resposta de formato inválido com exemplo e compactação do histórico. Feito em 18/12/2026; veja [Versionamento e negociação](#versionamento-e-negociação).
7. **Dados:** dataset com todas as tools, variação de frases, mais de um domínio, divisão treino/avaliação, contagem de tokens e exportação para o treino; linha de base do Ocean 1.2 no v2 e [limiares do bake-off](#limiares-do-bake-off) aprovados antes do treino. Feito em 22/12/2026.

## Questões em aberto

Idioma das descrições, conexão, exemplos em `summarize_results`, EJSON e orçamento em tokens foram decididos para a 0.16.0 ([decisões](#decisões-da-0160)). Continuam em aberto:

- Disponibilidade de geração guiada no ONNX Runtime GenAI com DirectML (spike, depois da 0.16.0).
- Várias chamadas por passo, conexão escolhida pelo modelo e exemplos de valores com opt-in, depois da 0.16.0.
- Limiar de linhas para TOON e `MaxToolResultTokens` do Ocean 2.0. A margem por formato do bake-off foi fixada nos [limiares](#limiares-do-bake-off).
