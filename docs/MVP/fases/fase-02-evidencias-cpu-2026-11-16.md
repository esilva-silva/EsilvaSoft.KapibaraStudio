# Validação parcial da Fase 02 em CPU — 16/11/2026

Snapshot `441d3e3b61abb4fd84ee8e16ab3ce1aef766c7ec`, Windows build 26300 (`win-x64`), AMD Ryzen 9 7900 (24 threads lógicas), cerca de 63 GiB disponíveis ao .NET, SDK 10.0.402 e runtime .NET 10.0.13. Execução por Codex a pedido do usuário, com KapiLab WinML e GenAI 0.18.0. Os quatro benchmarks reportaram provider `CPU`, sem fallback. As alterações locais nos testes limitam a execução com pesos reais a cenários `Explicit`, categoria `LocalModelIntegration`.

## F02-E01, F02-E02 e F02-E05 — autocomplete CPU real

Ambos são pacotes Apache-2.0, versão `4.0.0-preview.1`, contrato `editor-context-v2`. O comando `model validate --package <pasta> --strict-kapi --verify-hashes` retornou código 0 para cada pacote, com schema compatível e os 14 arquivos listados em cada manifesto verificados.

| Pacote | Revisão | SHA-256 do manifesto | SHA-256 de `model.onnx.data` |
| --- | --- | --- | --- |
| [Nano `cpu-int4`](https://huggingface.co/esilva/KapiCoder-Mongo-Nano-ONNX/tree/19cb747a1512f1f844e75a588734fc66fff2a8da/cpu-int4) | `19cb747a1512f1f844e75a588734fc66fff2a8da` | `7e7d810578804e99825e0ccbaceb28addad9e7899f68498e6f30567964e8b44` | `fda0e877e25ec3eff57dc912466c8de3a4c34ec42de2451be95c53eba4c28773` |
| [Small `cpu-int8`](https://huggingface.co/esilva/KapiCoder-Mongo-Small-ONNX/tree/2b61d5d474d9aa09c9b06d56bd076dd8a4cf9c2c/cpu-int8) | `2b61d5d474d9aa09c9b06d56bd076dd8a4cf9c2c` | `969322f360fa65220aea1598a1cc7ab1bf8be862f7a03d995e95f3c19f2136f6` | `e9e4f16dd9a97e1ab144879df0de85408156ff7d59e8868f2a736668b966cde1` |

Procedimento manual, sem MongoDB. Foram usados os 40 registros versionados de [`cursor-v4-smoke.jsonl`](../../../data/lab/cursor-v4-smoke.jsonl), SHA-256 `20cbac075dddd479218e61c5269753f350445554b03318d42dfef38266635537`. Houve um aquecimento descartado e uma medição de cada registro por condição, com uma sessão no modo experimental. As medições ocorreram na estação de desenvolvimento durante a rodada de validação, com outras atividades em paralelo. A entrada tem casos para inferência, mas não inclui respostas de referência para a pontuação de qualidade.

```powershell
dotnet tools/KapiLab/bin/Debug/net10.0/EsilvaSoft.KapibaraStudio.KapiLab.dll --workspace . bench autocomplete `
  --package <pasta> --device cpu --context-tokens <contexto> --max-tokens <saída> `
  --warmup 1 --iterations 1 --in data/lab/cursor-v4-smoke.jsonl --out tmp/<relatório>.jsonl
```

Nano usou 4096/64 e Small 8192/128. A segunda execução de cada pacote acrescentou `--session-mode`. Todos os comandos retornaram 0. Os relatórios locais v5 em `tmp/fase-02-{nano,small}-{disabled,session}.jsonl` guardam métricas e categorias por amostra.

| Pacote e condição | Saídas completas / truncadas | TTFT média / p95 (ms) | Ponta a ponta média / p95 (ms) | Tokens/s média | Acertos de cache |
| --- | ---: | ---: | ---: | ---: | ---: |
| Nano `Disabled` | 39 / 1 | 154,90 / 204,23 | 289,40 / 433,69 | 69,44 | 0/40 |
| Nano `--session-mode` | 39 / 1 | 95,19 / 147,72 | 223,59 / 364,06 | 73,11 | 40/40 |
| Small `Disabled` | 40 / 0 | 428,67 / 537,57 | 918,34 / 1643,57 | 19,24 | 0/40 |
| Small `--session-mode` | 40 / 0 | 230,60 / 363,38 | 689,89 / 1398,67 | 20,51 | 40/40 |

Pelos limites experimentais existentes de TTFT média/p95, o Nano ultrapassou a média T0 de 150 ms em `Disabled` e ficou dentro de 150/250 ms no modo experimental. O Small ficou dentro de 500/650 ms nas duas condições desta amostra. Os 40/40 acertos medem a sessão simulada. Continua pendente demonstrar taxa de acerto ≥ 95% no uso real e equivalência greedy ≥ 99% por IDs de tokens. O campo de RAM do processo após a carga veio ausente nos quatro relatórios v5. A medição independente está abaixo. Ambos os manifestos carecem de declaração de homologação do cache. A configuração do produto permanece `Disabled`.

### Qualidade de preenchimento com respostas de referência

O [corpus sintético v1](../../../data/lab/fase-02-autocomplete-qualidade-v1.jsonl) tem 16 lacunas em consultas, agregações e índices, com intenção e continuação esperada fixadas antes da inferência. SHA-256 local `544cfdf55eaac85e1e6a10805a0e7d66847cb0a70b5430f7e702ef905ef0c6ec`. O executor local em `tmp/fase02-harness/Program.cs` usou o leitor `editor-context-v2` do KapiLab e `AiAutocompleteProvider.GetCompletionAsync` com CPU, cache desativado, 4096/64 no Nano e 8192/128 no Small. Cada registro foi avaliado uma vez por pacote. Apenas prefixo, sufixo e contexto entraram no pedido. O acerto exigiu igualdade ordinal da sugestão com a referência após aparar espaços nas pontas. A sintaxe de `prefixo + sugestão + sufixo` foi checada com o parser JavaScript do Node sem executar o código nem conectar a MongoDB.

| Pacote | Acertos exatos | JavaScript sintaticamente válido | Casos divergentes |
| --- | ---: | ---: | --- |
| Nano INT4 | 6/16 (37,5%) | 9/16 | `sort-asc`, `limit`, `exists`, `count`, `regex`, `match`, `group`, `median`, `date`, `lookup` |
| Small INT8 | 11/16 (68,75%) | 14/16 | `sort-asc`, `exists`, `regex`, `match`, `lookup` |

Ambos sugeriram `-1` para ordenação crescente, apesar da instrução no comentário. Em `exists` e `regex` ambos avançaram além da lacuna e o sufixo existente deixou o JavaScript inválido. O Nano também produziu um nome de método diferente em `count`; o Small devolveu uma lacuna incompleta em `lookup`. O resultado reprova o preenchimento esperado nesses casos. As taxas descrevem este corpus pequeno, sem amostragem populacional ou evidência de qualidade no corpus cego. A homologação de qualidade fica aberta.

#### Reavaliação após corrigir identificadores partidos

No mesmo snapshot base com alterações locais, a limpeza do autocomplete explícito e a rota de avaliação do KapiLab passaram a usar o lexer e o catálogo existentes quando o cursor divide um identificador no Console `editor-context-v2`. A inserção preserva as duas partes do documento. Se vários símbolos se encaixam, a correção exige que a previsão identifique um deles ao ecoar a parte direita do identificador. Em `group`, por exemplo, o modelo devolveu `oup` e conteúdo adicional, e o editor precisa inserir apenas `ou` porque o `p` já consta no documento. Strings, ambiguidade e contexto do editor desabilitado foram exercitados nos testes de regressão. A limpeza verifica conteúdo proibido na geração antes de aproveitar uma sugestão reparada.

Nova execução com os mesmos 16 registros, SHA-256 idêntico, mesmas revisões CPU e orçamentos, cache `Disabled` e parser Node 24.16.0. O executor usou `AiAutocompleteProvider` com pesos reais. Restore em modo locked e build da solução passaram. Os testes focais passaram com 74 unitários e 25 de integração, incluindo o pipeline do editor e a guarda `RealModelHubAccessIsConfinedToExplicitLocalModelTests`. Nenhuma consulta foi executada.

| Pacote | Acertos exatos antes → depois | Sintaxe válida antes → depois | Divergência restante |
| --- | ---: | ---: | --- |
| Nano INT4 | 6/16 → 15/16 | 9/16 → 16/16 | `sort-asc` |
| Small INT8 | 11/16 → 15/16 | 14/16 → 16/16 | `sort-asc` |

Em `sort-asc`, a lacuna é o valor da direção. Os dois modelos ainda geraram `-1` para o pedido crescente. O documento recomposto é sintaticamente válido e ordena na direção errada. A correção de identificadores não determina valores a partir de comentários. A rodada usa o corpus que revelou o defeito e não estima qualidade em exemplos novos.

Relatórios locais `tmp/fase02-harness/nano-quality-after.jsonl` (SHA-256 `a8105bb13407cc3c4c5f58230422812c8f32253c17f1eabe4f1e8adfdd148a0e`) e `tmp/fase02-harness/small-quality-after.jsonl` (SHA-256 `7f8c6fa37203741588506630442f8feeeacffb0bbadef1d06e9dad51c853507a`).

#### Reavaliação após respeitar diretivas de ordenação

Os dois modelos haviam sugerido uma direção numérica válida, mas contrária ao comentário associado à consulta. O pós-processamento agora reconhece uma diretiva explícita de ordenação na linha imediatamente anterior a uma instrução MongoDB e verifica se a lacuna é a direção de uma ordenação de campo único. Se a diretiva cita um campo, ele precisa corresponder ao campo da lacuna. O lexer, o resolvedor de namespace e a forma `SortDirection` restringem a aplicação a esse contexto. O prompt e o corpus conservaram seus bytes.

Repetição local com os mesmos 16 registros (SHA-256 `544cfdf55eaac85e1e6a10805a0e7d66847cb0a70b5430f7e702ef905ef0c6ec`), revisões, orçamentos, CPU e cache `Disabled`. Os mesmos critérios de igualdade e sintaxe JavaScript foram aplicados. A única sugestão alterada em cada pacote foi `sort-asc`, de `-1` para `1`.

| Pacote | Acertos exatos | JavaScript sintaticamente válido | SHA-256 do relatório local |
| --- | ---: | ---: | --- |
| Nano INT4 | 16/16 | 16/16 | `cfb2f670dcdcab9596fbff24f2edac8b31ebeb609f4bcac32ca8b8669c4d6563` |
| Small INT8 | 16/16 | 16/16 | `889d6e8756989770cd18b2a989e4401f1359bab569bc64aeaf67b637e6004724` |

Relatórios locais em `tmp/fase02-harness/{nano,small}-quality-sort.jsonl`. Restore locked, build e 109 testes focais passaram (84 unitários e 25 de integração). Os testes novos usam outros campos, coleções e formulações. Exercitam as duas direções e preservam a saída do modelo quando o comentário se refere a outro campo, está separado por linha em branco, contém negação ou o cursor está fora do contexto de ordenação suportado. O resultado comprova a correção no corpus de regressão. A qualidade no corpus cego, o Linux nativo e o agente CPU continuam pendentes.

**Linux nativo pendente.** A máquina acessível executa Windows. Nenhum desktop Linux nativo foi disponibilizado à sessão. Para reproduzir em Linux, usar perfil descartável e Nano CPU, registrar distribuição, sessão gráfica e layout do teclado, e percorrer os passos da jornada abaixo. Acrescentar a lacuna `exists` do corpus, com o cursor antes de `ts`, e conferir que a prévia contém só `is`. WSL e Headless não foram usados para atribuir aceite a Linux nativo.

### RAM e TTFT com quatro sessões de prefixo

O executor local carregou uma instância do runtime ONNX por processo. Em cada condição, submeteu os mesmos quatro primeiros registros de `cursor-v4-smoke.jsonl` e repetiu os quatro na mesma ordem. As condições usaram cache `Disabled`, uma chave compartilhada ou quatro chaves distintas com vidas independentes. As chamadas foram sequenciais e os quatro caches permaneceram residentes durante a segunda rodada. O override `allowUnvalidatedPrefixCache` foi limitado à prova manual. O executor leu `WorkingSet64`, `PrivateMemorySize64` e `PeakWorkingSet64` do processo. A métrica `prefix_cache.reused_tokens` confirmou zero tokens reaproveitados sem cache e 227, 293, 178 e 261 na segunda rodada com quatro chaves, nos dois modelos.

| Pacote | Chaves de cache | Working set após repetir (MiB) | Pico de working set (MiB) | Após encerrar as sessões (MiB) | Após descarregar (MiB) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Nano INT4 | 0 | 818 | 1.011 | 818 | 95 |
| Nano INT4 | 1 | 915 | 1.066 | 819 | 95 |
| Nano INT4 | 4 | 1.231 | 1.399 | 847 | 96 |
| Small INT8 | 0 | 2.273 | 2.484 | 2.273 | 97 |
| Small INT8 | 1 | 2.780 | 2.915 | 2.332 | 98 |
| Small INT8 | 4 | 4.082 | 4.247 | 2.284 | 99 |

Com quatro sessões, o TTFT médio/máximo da segunda rodada foi 56,2/70,8 ms no Nano e 84,9/88,2 ms no Small. Os textos limpos da segunda rodada coincidiram 4/4 com `Disabled` em cada pacote. Esse recorte mede quatro sessões retidas, descarregamento explícito e igualdade da sugestão final. A coleta não mede o pior caso de janelas cheias, inatividade do runtime ou equivalência por IDs. O limite de RAM para aceite continua sem definição; o experimento registra valores observados, sem veredito de homologação. Saídas locais em `tmp/fase02-harness/{nano,small}-memory-{0,1,4}.jsonl` e `tmp/fase02-harness/{nano,small}-quality-0.jsonl`.

### Jornada do autocomplete em Windows nativo

O build de teste usou uma base LiteDB descartável. As únicas diferenças temporárias na composição foram o caminho fixo dessa base e a supressão das chamadas de atualização na entrada/saída. O código rastreado de produção foi restaurado após a compilação. Interface em pt-BR, tema escuro, Console sem conexão e texto sintético `db.items.fi`.

| Cenário | Resultado observado |
| --- | --- |
| Editor e autocomplete sem modelo | Digitação apresentou ghost determinístico; `Ctrl+Espaço` listou `find` e `findOne` com foco no editor. O painel de resultados permaneceu vazio. |
| Pedido explícito com Nano v4 | Após selecionar Nano e CPU nas preferências, o acorde físico `Control_L+slash` do controlador Windows acionou `Ctrl+;`. A tentativa com `Control_L+semicolon` não acionou a IA nesta sessão. Apareceram o indicador de carga e depois a prévia da IA local; a barra confirmou CPU. |
| Aceitar e desfazer | `Tab` inseriu a sugestão no buffer; `Ctrl+Z` restaurou exatamente `db.items.fi`. |
| Descartar | Novo pedido exibiu a prévia; `Escape` removeu a prévia e deixou `db.items.fi` sem `;`. |
| Editar com prévia visível | Digitar `n` removeu a prévia e deixou `db.items.fin`, sem inserir a sugestão anterior. |

A janela de teste deixou de aparecer após o encerramento. O fluxo observado cobriu o autocomplete no Windows; faltam Linux nativo, IME, leitor de tela e a jornada do agente. A edição com prévia visível não substitui a prova de resposta tardia durante geração nem o fechamento concorrente.

## F02-E03 e F02-E04 — agente e ciclo de vida

- **CPU real, autocomplete.** Três provas manuais com `KAPILAB_REAL_CPU_MODEL` apontando para o Nano foram aprovadas. `CancellingAfterARealTokenStopsNativeGenerationWithoutFinalChunk` recebeu um token e interrompeu sem chunk final. `CtrlCWhileModelRunAutocompleteIsGeneratingReturnsCancelledWithoutPublishingRecord` encerrou o processo de console com código 12 sem publicar sugestão. `CancellingDuringRealCpuInferenceKillsTheCurrentChildAndKeepsEarlierResults` preservou o resultado já concluído e confirmou o fim do processo filho. A primeira invocação direta da matriz falhou antes da inferência por falta de `DOTNET_HOST_PATH`; a repetição com caminho absoluto do SDK passou.
- **Automatizável.** `AiCompletionUiTests`, `LocalAgentComposedRuntimeTests` e `RealModelHubAccessIsConfinedToExplicitLocalModelTests` passaram 44/44 em conjunto. Os testes focais verificam fluxo e isolamento com doubles, incluindo recuperação sem replay. Restore `--locked-mode` e builds da solução e KapiLab passaram. Na rodada integral sem `LocalModelIntegration`, Agents passou 403/403, UnitTests teve 3.812 aprovados e 20 ignorados, e IntegrationTests teve 1.151 aprovados, 20 ignorados e uma falha de teardown por `WORKSPACE-LOG.DB.tmp` em uso em `ReservedIdIsDurableBeforeCreateAndSendAndRestoredWithoutAutomaticReplay`.
- **Agente CPU pendente.** O catálogo público do namespace `esilva` não apresentou pacote de agente. A árvore pública `da47aa4a11e96e6c2513c800f53e1a6dcaf9e3fb` do repositório de modelos não continha a nota KT-US09-T03. Falta a entrega do pacote de agente CPU ajustado, com revisão, licença, checksums, corpus e limites fixados. Continuam pendentes sucesso de tarefa, tools permitidas/recusadas com MongoDB descartável, cancelamento isolado entre conversas, liberação por inatividade/fechamento, retenção e recuperação reais. [Catálogo público de modelos](https://huggingface.co/esilva) · [Árvore pública do projeto de modelos](https://github.com/esilva-silva/KapibaraStudio.MongoIA/tree/da47aa4a11e96e6c2513c800f53e1a6dcaf9e3fb)
- **Desktop nativo.** A primeira abertura restaurou o workspace habitual e foi encerrada. A jornada de autocomplete acima foi realizada em outra instância, com perfil descartável. As validações nativas do agente seguem pendentes.

F02-E01 a F02-E05 permanecem abertas. O [catálogo](../02-requisitos-e-estado.md) conserva os estados de MVP-008 e MVP-011 a MVP-013.

A suíte do KapiLab com `TestCategory!=LocalModelIntegration` teve 741 aprovados e um ignorado. `node scripts/check-docs-reader.cjs` e `git diff --check` passaram.
