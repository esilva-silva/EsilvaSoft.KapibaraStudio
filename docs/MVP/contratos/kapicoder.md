# KapiCoder 1.2

Em 14/12/2026, os oito repositórios receberam a tag **v1.2.0**. A versão do Studio segue um ciclo independente. A mudança de identidade preserva os pesos e os tokenizers. A condição experimental e as limitações descritas nos cards continuam válidas.

## Kapi River 1.3 e 1.3-b (17/12/2026)

O River atual (agent-lite-v1) foi republicado como **Kapi River 1.3**, tag `v1.3.0`, só em `dml-fp16`. O River-P, Ocean podado para a forma do Qwen3-1.7B e curado por destilação, saiu como **Kapi River 1.3-b**, tag `v1.3.0-b`, em repositório próprio. Ele ficou abaixo do River 1.3 (92/135 contra 117/135 no bake-off FP16 em 4096, sem raciocínio) e entra no Studio só como perfil experimental `lite-b`, de escolha manual. Os checkpoints bf16 ficam nos repositórios `-Training` privados. A partir do Studio 0.16.0, Dew e Ocean Classic, cujos repositórios saíram do Hub, não aparecem mais no download. Pacotes já instalados continuam reconhecidos.

| Modelo | Destino em esilva | Tag | SHA |
|---|---|---|---|
| Kapi River 1.3 | [KapiCoder-River-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-River-Mongo-ONNX) | `v1.3.0` | `2b892548488c9b3098d53cf626c0a305655c9c85` |
| Kapi River 1.3-b | [KapiCoder-River-B-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-River-B-Mongo-ONNX) | `v1.3.0-b` | `90f0838cdb3d9e0a754ae9ae373961473e1643bd` |

## Como escolher

- [Autocomplete](https://huggingface.co/collections/esilva/kapicoder-autocomplete-6b1ff2c3c112fa70ff1eca67) oferece Mist para uso leve e Stream para uma configuração maior. O primeiro download sugerido continua sendo Mist em CPU INT4.
- [Agentes](https://huggingface.co/collections/esilva/kapicoder-agents-6b1ff2c44917b3312de99eb6) reúne River 1.3, River 1.3-b (experimental) e Ocean para download desde o Studio 0.16.0. O modo automático prefere Ocean entre os pacotes instalados que cabem na memória e nunca escolhe o River 1.3-b. A escolha manual é preservada.
- Dew e Ocean Classic saíram do Hub e não aparecem mais no download, nem com **Mostrar modelos legados**; pacotes instalados continuam reconhecidos. O antigo Agent corresponde ao Classic. O Agent-B corresponde ao Ocean. Os nomes das pastas antigas continuam aceitos. As cópias em cache só são reaproveitadas quando conferem com os hashes da revisão solicitada.
- Os quatro SlopCoder passaram a privados. Instalações locais continuam legíveis. O download anônimo dos pacotes SlopCoder foi encerrado. Abyss permanece reservado.

## Publicações

| Modelo | Origem | Destino em esilva | SHA de v1.2.0 |
|---|---|---|---|
| Kapi Mist 1.2 | `KapiCoder-Mongo-Nano` | [KapiCoder-Mist-Mongo](https://huggingface.co/esilva/KapiCoder-Mist-Mongo) | `613b0fcba0373c6682f3521eb63102e9a2d7889d` |
| Kapi Mist 1.2 | `KapiCoder-Mongo-Nano-ONNX` | [KapiCoder-Mist-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-Mist-Mongo-ONNX) | `a480125c256f92f442582483dac4bb6805fe9da3` |
| Kapi Stream 1.2 | `KapiCoder-Mongo-Small` | [KapiCoder-Stream-Mongo](https://huggingface.co/esilva/KapiCoder-Stream-Mongo) | `6b98e5cccede7092ef12a6d040aec223e82bdcf6` |
| Kapi Stream 1.2 | `KapiCoder-Mongo-Small-ONNX` | [KapiCoder-Stream-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-Stream-Mongo-ONNX) | `f6f8a59754ef3221c4208a40556167d7dda66be2` |
| Kapi Dew 1.2 | `KapiCoder-Mongo-Agent-Nano-ONNX` | [KapiCoder-Dew-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-Dew-Mongo-ONNX) | `e01e693217e374027bdf911bd6a716409408ca71` |
| Kapi River 1.2 | `KapiCoder-Mongo-Agent-Lite-ONNX` | [KapiCoder-River-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-River-Mongo-ONNX) | `a7c40b7f12f55c432a5259c5bea0191b6dc77058` |
| Kapi Ocean 1.2 | `KapiCoder-Mongo-Agent-B-ONNX` | [KapiCoder-Ocean-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-Ocean-Mongo-ONNX) | `820f5ae778f38377170d9b64b626ad5bd07cdaba` |
| Kapi Ocean Classic 1.2 | `KapiCoder-Mongo-Agent-ONNX` | [KapiCoder-Ocean-Classic-Mongo-ONNX](https://huggingface.co/esilva/KapiCoder-Ocean-Classic-Mongo-ONNX) | `0e6ca091c19024cdb9b0c3a380b5655c0d056ae6` |

## Versões e compatibilidade

O catálogo `kapicoder.json` separa a identidade estável, a geração de treinamento, a versão comercial e o SHA por distribuição. O nome usa os dois primeiros componentes. As versões 1.2.0 e 1.2.2 aparecem como 1.2, enquanto 1.10.4 aparece como 1.10. A versão completa fica nos detalhes e no manifesto. Cada modelo pode evoluir de forma independente.

As tags históricas foram preservadas. No Dew, o inventário de `9fb7fa9` e `eb1a61c` apresentou os mesmos arquivos e hashes. A geração é `agent-nano-v3`. Os dados de memória do v2 são uma referência provisória. O limite de contexto depende do dispositivo e da memória disponível. Os pacotes experimentais Snapdragon mantêm suas revisões próprias.

## Kapi Dew 1.2 em notebooks

Em **Preferências → Agente local**, escolha **Kapi Dew 1.2** no perfil e selecione o dispositivo. A escolha do dispositivo só se aplica ao Dew 1.2.0 Qwen3 Nano `dml-int4-kq`. Os arquivos publicados permanecem intactos. A CPU usa os mesmos pesos INT4 com compartilhamento de buffers KV desativado. O raciocínio começa desligado.

O modo automático prioriza a GPU dedicada, depois a integrada e por fim a CPU. A preferência manual fixa o dispositivo mesmo em caso de falha. A tela mostra o dispositivo da sessão carregada, o contexto e o motivo de redução ou troca. Duas GPUs com os mesmos IDs de fabricante e produto ficam fora da seleção individual para evitar atribuir a execução ao adaptador errado.

- Na MX550 de 2 GB o teto inicial é 1.024 tokens. A tabela provisória exige 1.887 MiB mais 400 MiB de margem nessa janela. Em 512 tokens são 1.303 + 400 MiB. Com menos de 1.703 MiB disponíveis, o automático passa ao próximo dispositivo.
- Na Iris Xe o teto inicial é 2.048 tokens. O orçamento local do DXGI em memória unificada e a RAM livre precisam comportar a estimativa. A memória compartilhada não é somada à VRAM da MX550.
- A CPU usa até 4.096 tokens e deixa o ONNX Runtime escolher o número de threads. O Studio consulta a RAM livre. Os 35 GB instalados não constituem uma reserva para o agente.

O agente reserva espaço para a resposta, remove trocas antigas completas se necessário e pode omitir descrições de ferramentas mantendo seus nomes e esquemas. Resultados têm limite em bytes e indicação de truncamento. Se faltar contexto, o automático tenta uma janela maior em outro dispositivo. O agente preserva o resultado das chamadas já concluídas. Uma geração que já emitiu conteúdo não é reiniciada.

### Medição local

Após compilar a solução, execute na raiz do repositório com PowerShell. Aponte para a pasta que contém `genai_config.json`. O teste explícito lista as chaves DirectML detectadas e mede a CPU por padrão.

```powershell
$env:KAPI_AGENT_MODEL = 'C:\modelos\KapiCoder-Dew-Mongo-ONNX-dml-int4'
$env:KAPI_DEW_DEVICE = 'cpu'
$env:KAPI_DEW_TURNS = 30
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests --no-build --filter Name=MeasureDew --logger "console;verbosity=normal"
```

Para cada GPU, use a chave impressa em `KAPI_DEW_DEVICE`. Defina `KAPI_DEW_CONTEXT` em 512 ou 1024 na dedicada e 1024, 2048 ou 4096 na integrada. A medição usa uma pergunta curta e a janela funciona como teto. Compare `KAPI_DEW_CAPTURE` em 0 e 1 com `KAPI_DEW_SHARE=1` e depois ambos em 0. Em CPU, compare `KAPI_DEW_THREADS` em 0, 2, 4, 6, 8 e 10. Cada execução registra carga, primeiro token, vazão e picos amostrados a cada 50 ms. Em memória unificada, o segmento local pode representar RAM compartilhada.

## Recuperação

Para recuperar uma instalação, selecione a pasta anterior preservada ou baixe a revisão histórica pelo SHA. Confira o manifesto antes de usar o pacote. Não reutilize uma tag para publicar uma correção. Crie uma versão de patch e fixe o novo SHA. A revisão de continuidade do Ocean Classic está prevista para 14/03/2027.
