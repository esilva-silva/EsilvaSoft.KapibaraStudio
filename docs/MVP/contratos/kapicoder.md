# KapiCoder 1.2

Em 14/12/2026, os oito repositórios receberam a tag **v1.2.0**. A versão do Studio segue um ciclo independente. A mudança de identidade preserva os pesos e os tokenizers. A condição experimental e as limitações descritas nos cards continuam válidas.

## Como escolher

- [Autocomplete](https://huggingface.co/collections/esilva/kapicoder-autocomplete-6b1ff2c3c112fa70ff1eca67) oferece Mist para uso leve e Stream para uma configuração maior. O primeiro download sugerido continua sendo Mist em CPU INT4.
- [Agentes](https://huggingface.co/collections/esilva/kapicoder-agents-6b1ff2c44917b3312de99eb6) reúne Dew (Nano v3, raciocínio curto opcional inicialmente desligado), River, Ocean e Ocean Classic. O modo automático prefere Ocean entre os pacotes instalados que cabem na memória. A escolha manual é preservada.
- Para baixar Ocean Classic, ative **Mostrar modelos legados**. O antigo Agent corresponde ao Classic. O Agent-B corresponde ao Ocean. Os nomes das pastas antigas continuam aceitos. As cópias em cache só são reaproveitadas quando conferem com os hashes da revisão solicitada.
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

As tags históricas foram preservadas. No Dew, o inventário de `9fb7fa9` e `eb1a61c` apresentou os mesmos arquivos e hashes. A geração é `agent-nano-v3`. Os dados de memória do v2 são uma referência provisória. O limite de contexto depende do orçamento da GPU. Os pacotes experimentais Snapdragon mantêm suas revisões próprias.

## Recuperação

Para recuperar uma instalação, selecione a pasta anterior preservada ou baixe a revisão histórica pelo SHA. Confira o manifesto antes de usar o pacote. Não reutilize uma tag para publicar uma correção. Crie uma versão de patch e fixe o novo SHA. A revisão de continuidade do Ocean Classic está prevista para 14/03/2027.
