# OC-10-004 — Cancelamento e recursos no streaming ONNX

[Ficha](../tasks/fase-10/OC-10-004-proteger-inferencia-local.md) · [Fase 10](../09-Fases/fase-10.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Linha de base

| Sinal anterior ao primeiro item | Resultado na implementação anterior |
| --- | --- |
| Token da solicitação cancelado | O streaming encerra com cancelamento antes de preparar o modelo. |
| Token do consumidor cancelado | O streaming encerra com cancelamento antes de preparar o modelo. |
| Sessão de cache de prefixo encerrada | O streaming alcança a preparação e informa que o modelo não foi inicializado. A falha tem precedência sobre o cancelamento da sessão. |

O build passou com zero avisos ou erros. A seleção de streaming e cache aprovou 17 casos e reproduziu a divergência da sessão já encerrada. O adaptador usa um dublê de acesso a arquivos e permanece sem modelo inicializado. O limite da prova inicial é a entrada pública do streaming. [Adaptador](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.OnnxAdapter/OnnxLocalModelRuntime.cs) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/OnnxLocalModelRuntimeStreamingTests.cs)

**Rastreabilidade local** `tmp/oc10-validation/oc-10-004-before.trx` e `oc-10-002-003-004-before-build.log` na mesma pasta.

## Extração e aceite

O adaptador verifica o tempo de vida da sessão antes de preparar o prompt. `OnnxGenerationStream` concentra worker, canal, lease e publicação. O worker conserva parâmetros e decodificador até completar sua limpeza. O registro de terminação é descartado antes de liberar o gerador. Em cancelamento ou abandono antes do resultado final, a leitura encerra, aguarda o worker e invalida o cache da sessão. Após entregar um final válido, o cache continua elegível para reúso.

| Cenário sintético | Resultado |
| --- | --- |
| EOS sem crescimento da sequência, ID de parada, limite e fragmento vazio | O último token real não é repetido. O flush é emitido uma vez como resultado final. |
| Falha no decoder ou no flush | A sessão é liberada antes da propagação da falha e o iterador deixa de publicar o final. |
| Cancelamento ou abandono com o decoder retido | A terminação é solicitada. O worker termina a limpeza e uma segunda sessão conclui de forma independente. |
| Saída já enfileirada | O token é verificado antes da entrega. O cache depende da entrega do resultado final e da ausência de falha ou cancelamento. |

A fachada passou de 522 para 415 linhas físicas. A extração acrescenta o worker de 158 linhas e a ponte interna de gerador. A fachada mantém opções nativas e seleção de fallback. O build passou sem avisos ou erros. Os 31 unitários e as 18 integrações conjuntas passaram. As provas usam parâmetros, gerador e decoder sintéticos, sem pesos. A adaptação e os efeitos de terminação no driver real têm validação própria. [Worker](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi.OnnxAdapter/OnnxGenerationStream.cs)

**Rastreabilidade posterior** `oc-10-003-004-005-after-build.log`, `oc-10-004-after.trx` e `oc-10-003-004-005-integration.trx` em `tmp/oc10-validation`.
