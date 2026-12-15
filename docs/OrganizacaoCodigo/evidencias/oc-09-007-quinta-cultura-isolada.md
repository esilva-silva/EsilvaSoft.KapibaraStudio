# OC-09-007 — Ensaio isolado de uma quinta cultura

[Ficha](../tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md) · [Fase 09](../09-Fases/fase-09.md) · [Guia para acrescentar outro idioma](../06-Internacionalizacao/adicionar-idioma.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Ensaio executado

A cópia descartável recebeu uma opção `qaa` após os quatro idiomas, seis recursos JSON incorporados e uma fixture focada. Os textos de ensaio usam o prefixo `⟦QAA⟧` e conservam o restante dos valores ingleses. A chave `newTab` foi omitida apenas nessa cultura para testar o fallback real. A prova confirmou seis nomes de manifesto para `qaa`.

| Verificação | Resultado |
| --- | --- |
| Registro, seletor e normalização | `PreferencesViewModel.Language` seleciona qaa e atualiza o workspace. ` QAA ` normaliza para `qaa`. |
| Resolução e formatação | O texto marcado é resolvido. O placeholder de documento e a marca do produto são formatados com seus valores. |
| Fallback | `newTab` resolve pelo inglês. Uma chave ausente nas duas culturas usa `[[chave]]`. |
| Persistência e reabertura | Um segundo `WorkspaceViewModel` lê a mesma sessão sintética e restaura qaa e o script Extended JSON com `$numberLong`. |
| Lista publicada | A árvore ativa tem os quatro diretórios `en`, `es`, `pt-BR` e `zh-CN`. O projeto Desktop lista os quatro conjuntos e o índice. |

O primeiro restore bloqueado da cópia encontrou NU1900 ao consultar metadados do NuGet no sandbox. A repetição com rede autorizada passou com a auditoria padrão. A compilação da fixture identificou dois usos de matrizes constantes pelo analisador, corrigidos apenas na cópia e no rascunho. O build final passou com zero avisos ou erros e o ensaio aprovou um teste.

O ensaio verifica seleção no ViewModel e persistência em repositório de memória. Os textos de qaa são dados de teste. Os PNGs e nomes acessíveis dos quatro idiomas publicados foram verificados nas fichas anteriores. [Catálogo publicado](oc-09-002-recursos-incorporados.md) · [Nomes acessíveis](oc-09-006-nomes-de-licencas.md)

**Rastreabilidade local** `tmp/oc09-validation/oc-09-007-trial.trx`, `oc-09-007-trial-verified-build.log` e `oc-09-007-prepare.log` na mesma pasta. A cópia preparada está sob `tmp/oc09-validation/oc-09-007-snapshots`.

## Validação acumulada

No Windows e no Ubuntu WSL, passaram restore bloqueado, build com zero avisos ou erros, 4.096 unitários, 403 testes de infraestrutura de agentes e 51 integrações selecionadas em cada sistema. A suíte unitária registrou 20 casos ignorados por sistema. As duas execuções usaram os quatro idiomas publicados. No Ubuntu, a primeira tentativa encontrou o SDK temporário ausente. A repetição usou uma instalação reconstruída do mesmo SDK 10.0.405 e um cache local novo.

**Rastreabilidade do lote** `oc-09-final-build.log` e `oc-09-final-*.trx` em `tmp/oc09-validation`. Saída do Ubuntu em `tmp/oc-linux-sdk-10.0.405/oc-09-final-retry.log`.
