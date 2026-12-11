# Contratos de IA local e avaliação

IA local é opcional. Digitação não carrega modelo nem gera inferência; `Ctrl+;` solicita autocomplete explicitamente. O agente usa envio humano e o [catálogo seguro](tools-agentes.md). Sem modelo, editor, consultas e sugestões determinísticas continuam funcionando.

No Console JavaScript com `editor-context-v2` e contexto do editor habilitado, o pós-processamento de `Ctrl+;` pode reparar uma lacuna dentro de um identificador do catálogo. O lexer verifica a posição e a inserção conserva tanto o prefixo quanto o sufixo do documento. Se vários nomes do catálogo se encaixam, o trecho gerado deve identificar um deles pelo eco da parte direita. A regra opera sobre a prévia em memória.

Para uma lacuna de direção em uma ordenação MongoDB de campo único, um comentário de linha imediatamente anterior à instrução pode explicitar a direção. O pós-processamento reconhece diretivas de ordenação crescente ou decrescente em português, inglês e espanhol. Se a diretiva nomeia um campo, o nome deve corresponder ao campo em edição, ignorando a caixa no comentário. A regra só corrige uma sugestão literal `1` ou `-1` e usa o lexer, o resolvedor de namespace e a forma `SortDirection` do catálogo. Comentários soltos, negações, instruções ambíguas e expressões fora desse recorte seguem o fluxo normal da sugestão.

## Prompt `local-agent-qwen3-v1`

`LocalAgentPromptBuilder` é puro; não concede permissões nem executa tools. O adapter aplica o template do pacote; o fallback de renderização é espelho para comparação offline, nunca substituição silenciosa em produção.

- Sistema pt-BR, mais newline e extra não vazio; acima de 2.048 bytes UTF-8 usa a versão curta existente.
- Usuário usa `System.Text.Json` padrão, campos ordenados `message`, `context`, `attachments`; anexos com `kind`, `name`, `content`, até 32 anexos e 65.536 caracteres. Preservar escapes Unicode/HTML do encoder .NET.
- Schemas do registry retiram somente `$schema`/`$id` para o envelope `type/function`, com `name/description/parameters`. Descrições compartilhadas em inglês, até 200 caracteres para tools do produto; catálogo e runtime usam a mesma tabela.
- Mensagens do template têm `role/content`; assistant conserva `<tool_call>` textual, sem campos estruturados `tool_calls`/`reasoning_content`. Montar sistema e histórico; reanexar o usuário atual quando a última mensagem não for esse mesmo usuário, inclusive após resposta de tool ou force-close.
- Raciocínio entre turnos é removido pela sessão; não apagar indiscriminadamente raciocínio bruto de passos em andamento. Quando desativado, acrescentar `disabledGenerationSuffix` do pacote após o generation prompt. `ForceCloseText` também pertence ao pacote.
- Saída de tool tem `status/result/error/truncated` e truncamento UTF-8 por rune. Envelope inválido produz `InvalidToolCallFormat`, com o retry existente.
- Tool fora do plano do turno, inclusive nome permanentemente recusado, e chamada além de `maxToolCallsPerTurn` nunca viram `ToolRequested`: o turno encerra com `InvalidToolCallFormat`, sem retry. O detalhe tipado distingue envelope inválido, tool fora do plano e limite de chamadas, sem publicar o nome ou a saída bruta da tool rejeitada. Devolver o erro ao modelo em vez de encerrar continua em aberto com o repositório de modelos.
- Texto externo (mensagem, contexto autorizado, anexos e resultado de tool) só chega ao modelo como string JSON com `<` e `>` escapados; não abre `<tool_call>`, `<think>` nem marcador de turno. O prompt de sistema por turno com marcador reservado é recusado com `ContextRejected` antes do modelo.
- Estouro de janela (prompt renderizado mais orçamento do passo e resposta) é verificado pelo runtime antes do primeiro token e publicado como `LocalContextExhausted`, vindo como exceção de contexto ou como indisponibilidade `ContextOverflow` do serviço de modelos; o modelo continua carregado e o histórico do turno é revertido.
- Cancelamento ou falha com raciocínio aberto fecha o bloco com `ReasoningCompleted` e resultado `Cancelled` ou `Failed`. Turno cancelado ou falho não deixa mensagens no histórico da sessão.
- `AgentTurnRequest.SamplingSeed` é repassado como semente a todos os passos do turno; ausente, mantém a aleatoriedade do runtime. Temperatura, top-p e top-k vêm de `generation.agent`, no modo com ou sem raciocínio do passo.
- O dispositivo é decidido no primeiro passo do turno: só ele pode recomeçar em CPU quando o acelerador falha antes do primeiro pedaço (`AllowAccelerationFallback`). Falha do acelerador em passo posterior encerra o turno com `LocalGenerationFailure`.

A prova de referência de 11/10/2026 usou GenAI 0.15.2. Seu template nativo simplifica schemas antes do Jinja: `type/function` vira `name/description/parameters`; propriedades conservam só `type/description`, nessa ordem, `string` vira `str`, tipo não textual vira `str`, e tipo ausente continua ausente. `required`, `enum`, limites, objetos aninhados e `items` não chegam ao template. A transformação só pertence ao espelho de renderização; schemas do registry permanecem completos. O template nativo conserva `<think>` bruto; o espelho HF recebe `reasoning_content=""` apenas para impedir extração automática.

Pacotes novos declaram `agentContract: "local-agent-qwen3-v1"` separadamente de `contextContract: "editor-context-v1"`. `model validate --strict-kapi` exige contrato conhecido no bloco agent. Pacotes anteriores continuam carregáveis sem satisfazer o gate estrito. No produto, um `agentContract` declarado e desconhecido torna o pacote indisponível como agente, com motivo `AgentContractUnsupported`; a ausência do campo não impede o uso. O SHA-256 de `chat_template.jinja` é conferido contra `reasoning.templateSha256` na leitura do metadata, e divergência invalida o pacote. Alteração de runtime/template exige repetir paridade; versionar o contrato se os bytes mudarem. A versão atualmente fixada é determinada por Directory.Build.props/locks; a prova antiga não homologa uma atualização.

Famílias de prompt (KS-US11, 07/12/2026): o par `agent.promptFormat` / `agentContract` escolhe a família do pacote em `AgentPromptFamilies`.

| Família | Formato | Contrato | `model.type` |
| --- | --- | --- | --- |
| Qwen3 | `qwen3-chatml-tools-v1` | `local-agent-qwen3-v1` | `qwen3` |
| DeepSeek-R1 sobre Qwen3 | `deepseek-r1-qwen3-tools-v1` | `local-agent-r1q3-v1` | `qwen3` |
| Qwen3.5 | `qwen35-chatml-tools-v1` | `local-agent-qwen35-v1` | `qwen3_5` |

Todas as famílias usam o mesmo protocolo de tools (`qwen-hermes-json`) e o mesmo formato de raciocínio (`qwen3-think`, IDs declarados no metadata); o texto do prompt continua vindo do `chat_template.jinja` do pacote. O que muda por família:

- `model.type`;
- os marcadores de papel exigidos no tokenizer;
- as sequências de parada.

Um pacote `qwen3` sem `agent.promptFormat` continua na família Qwen3. Contrato de outra família, ou família desconhecida, não é servido como agente. Só o Qwen3 tem goldens de bytes e tokens; as famílias novas não têm paridade nem pacote real validado (KS-US11-T02 e T03).

Pacote publicado do agente (KS-US06-T01, 11/12/2026): o download lista por último `esilva/KapiCoder-Mongo-Agent-ONNX`, variante `dml-fp16` (agent-v2, Qwen3-4B-Thinking-2507, `local-agent-qwen3-v1`, Apache-2.0), fixado no commit da tag `v0.2.0-preview` (`AgentModelPublications.Revision`); o Nano CPU INT4 continua como seleção inicial. A instalação vai para `KapiCoder-Mongo-Agent-ONNX-dml-fp16`. A dica do download o identifica como candidato não qualificado: o pacote reprova gates T4 bloqueantes no repositório de modelos e não tem medida em CPU. Os testes de catálogo usam `HttpMessageHandler` falso; o download real (cerca de 8,1 GB) fica em `AgentPublicDownloadManualTests`, Explicit.

As fixtures versionadas em `tools/KapiLab.Tests/Fixtures/local-agent-qwen3-v1` contêm entrada, texto renderizado UTF-8 sem BOM e IDs de tokens. O script `scripts/lab/parity_local_agent_qwen3.py` não acessa rede/pesos nem regrava fixtures na validação. Autoria exige `--generate-fixtures`. Provas nativas são Explicit com `KAPI_QWEN3_TOKENIZER_PACKAGE`; um carrier sintético prova sequência, não qualidade Qwen3, logits/KV, GPU/NPU ou task success.

## EOS, cancelamento e cache experimental

Com o histórico habilitado, o painel grava a mensagem do usuário e a marca de turno local pendente antes de iniciar inferência. O salvamento normal de fim de turno limpa a marca. Ao reabrir uma conversa com essa marca, o painel conserva mensagens e resumos de tools anteriores, exibe o aviso de interrupção e não reenvia a mensagem, cria sessão de provider ou carrega o modelo. Esta migração aditiva do registro de conversa para v3 usa o mesmo proprietário LiteDB; v1 e v2 continuam legíveis e só são regravados em um salvamento válido.

Após `GenerateNextToken`, consumir token apenas se a sequência cresceu. EOS pode concluir sem anexar ID; reler o último token duplicaria texto. Preservar último token válido mesmo quando a geração terminou. Streaming e coleta seguem o mesmo laço/marcadores.

`PrefixCacheState` tem identidade opaca de sessão, modo, teto e lifetime; tokens antigos não autorizam reuso. Capturar identidade por aba/documento/conexão/banco/coleção/linguagem e invalidar ao mudar contexto. Não serializar identidade, tokens de cancelamento, KV, texto ou resultados.

No caminho CPU experimental, até quatro generators LRU por modelo, prefixo comum calculado por IDs e reprocessamento mínimo de 32 tokens; prompts menores fazem prefill completo. Chat avulso, autocomplete com sampling e GPU/NPU não usam esse caminho. Os passos de um turno do agente local usam o mesmo mecanismo como sessão de geração do turno: com `PrefixCacheMode=Reuse` o provider pede a todos os passos a mesma sessão opaca (`agent-turn:<id do turno>`, sem texto nem identidade de aba), o runtime volta ao prefixo comum por IDs e reprocessa só o que mudou, e a sessão é encerrada ao fim do turno por conclusão, falha ou cancelamento. Nada é reaproveitado entre turnos. O histórico textual e o prompt renderizado são os mesmos do caminho sem sessão; como o gerador nativo conserva a amostragem com que foi criado, passos com amostragem diferente (com e sem raciocínio, ou outra semente) usam geradores distintos. Sem o opt-in, sem homologação do pacote ou fora de CPU, cada passo continua refazendo o prompt completo. Serviço mantém serialização. Cancelamento/falha/abandono invalida sessão; fechar aba invalida, mas trabalhador em uso libera ao retornar; trocar modelo/provider/configuração libera runtimes anteriores sem dispose concorrente.

Produto exige simultaneamente `PrefixCacheMode=Reuse` e metadata `runtime.prefixCache="reuse"` em pacote CPU homologado. Padrão Disabled. `runtime` presente precisa ser objeto; ausência não impede carregar nem concede reuso. Desktop não usa `allowUnvalidatedPrefixCache` do laboratório. `PrefixCacheReusedTokens`, hit/miss, TTFT e invalidações não devem registrar texto/identidade em tags.

Checar cancelamento antes de cada chunk, mesmo com trabalhador concluído e saída enfileirada. Consumir chunk final aguarda limpeza sem cancelar sessão concluída normalmente. Prova de paridade não habilita cache por conta própria. Gates experimentais: equivalência greedy ≥99%, sem perda de qualidade, hit real ≥95%, média/p95 T0 ≤150/250 ms e T1 ≤500/650 ms; TTFT/RAM e aceite por pacote permanecem necessários.

## Contexto, fallback e medições

`editor-context-v1` é o contrato de contexto do autocomplete e o padrão de pacotes que não declaram contrato. `editor-context-v2` (pacotes que o declaram, alunos cursor-in-call v4) acrescenta a linha `TARGET FIELDS: <coleção>: caminho:tipo, ...` logo após `KNOWN NAMES`, com os campos e tipos do schema inferido já em cache da coleção alvo do statement (sem I/O; `_id` e caminhos sensíveis fora; até 96 campos e 2048 caracteres; sem campos, bytes iguais ao v1), e só nele a saída passa pelo fechamento de delimitadores internos: quando o sufixo traz apenas os fechamentos externos e termina o statement, acrescentam-se de 1 a 4 internos que faltam (`CompletionOutputProcessor.CloseInnerDelimiters`, espelho de `close_inner_delimiters` do repositório de modelos). Pacotes v2 ficam inválidos em builds anteriores. O orçamento do tier do modelo vem do pacote (`recommendedContextTokens`/`recommendedCompletionTokens`; alunos cursor-in-call: Nano 4096/64, com 8192 opcional digitado, Small 8192/128, Big 16384/128) e, ao escolher o modelo, vence a estimativa do perfil de hardware, limitado apenas pela janela declarada do modelo; pacotes sem recomendação continuam com a estimativa por memória. Variantes experimentais de seções (formato B) e JSON (formato E) permanecem hipóteses de laboratório, não novo padrão do editor. Compartilhar somente fontes habilitadas e captura autorizada; respeitar opt-in de entrada JSON, limites de contexto/saída, origem e descarte de resposta obsoleta. Erro/ausência de modelo não autoriza trocar silenciosamente de provider.

No pedido explícito, a entrada JSON só segue para o prompt quando a fonte do painel está habilitada e a opção de incluir entrada JSON no contexto da IA local está marcada. Essa opção vem desligada e é independente da opção de recuperação da entrada ao reabrir um rascunho.

Orçamento manual de referência da busca de nomes: 64 KiB por tecla; workloads devem usar a mesma dimensão/carga declarada na medição, sem promover testes de benchmark ao CI. Avaliação de contexto exige modelos reais e corpus/versão explicitados; não inferir qualidade a partir de fake ou hipótese experimental. Os detalhes executáveis, formatos e comandos do laboratório estão em [KapiLab](../../../tools/KapiLab/README.md) e [fixture kapi-sim](../../../tools/KapiLab/Fixtures/kapi-sim/README.md).

`bench autocomplete --session-mode --device cpu` mede snapshots sucessivos fornecidos pelo autor, na ordem JSONL, sem inventar hit rate. Excluir aquecimento e separar hit/miss/mistura; preservar hash da mesma biblioteca ORT entre referência e IDE. Benchmark, download Hub e pesos reais são manuais/opt-in, nunca CI/release. A [baseline](../09-baseline-de-validacao.md) registra o alcance das provas já realizadas.

`agent bench` reaproveita o executor de `agent run` com aquecimento descartado, métricas de saída por passo em opt-in, pico de memória amostrado e relatório sem conteúdo bruto. Requer `--allow-benchmark` fora do CI; as provas sintéticas de parsing e resumo não medem desempenho nem aceitam um pacote.
