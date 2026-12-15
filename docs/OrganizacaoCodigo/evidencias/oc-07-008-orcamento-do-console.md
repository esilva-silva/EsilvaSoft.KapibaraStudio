# OC-07-008 — Orçamento do Console e recuperação de texto

[Ficha](../tasks/fase-07/OC-07-008-conservar-limites-do-console.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

A seleção inicial aprovou 39 casos. Acrescentada antes do recorte, a prova de fronteira aprovou 100 resultados, rejeitou o 101º com mensagem localizada e conservou os primeiros 100. A chamada seguinte recomeçou no resultado 1. Cada chamada descartou sua sessão independente. A seleção ampliada aprovou 40 casos, com build serial sem avisos ou erros.

| Risco | Controle observado | Prova |
| --- | --- | --- |
| Alto. Consumo excessivo em uma execução | Validação de script e documentos, limite de tempo, cancelamento ligado à solicitação e orçamento próprio no Jint. | A sequência sintética de 100 e 101 expressões mede o limite de resultados, sem operações de banco. |
| Alto. Execução involuntária de texto recuperado | Script e Agregação entram como Texto com origem e conteúdo preservados. Adaptar para Console depende de ação explícita. | Os rascunhos são restaurados, persistidos e reabertos com os metadados de arquivo e de origem. A tentativa de executar no modo recuperado é recusada. |
| Alto. Perda do destino ou dos controles de escrita | Cada execução usa a sessão da solicitação. As operações mantêm perfil, validação, confirmação e auditoria no caminho existente. | A seleção do Console incluiu testes de isolamento simultâneo e UUIDs. |

[Runtime](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/ConsoleRuntime.cs) · [Prova do limite](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConsoleRuntimeTests.cs) · [Recuperação legada](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LegacyDraftRecoveryTests.cs)

**Rastreabilidade local** `oc-07-008-original-unit.trx`, `oc-07-008-before-build.log` e `oc-07-008-before-unit.trx` em `tmp/oc07-validation`. O primeiro build não serial falhou sem diagnóstico. A repetição serial completou e produziu os binários usados nesta linha de base.

## Extração e aceite

[ConsoleExecutionBudget](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/ConsoleExecutionBudget.cs) concentra validação, prazo ligado ao token do chamador, configuração do Jint e contagem do volume de saída por execução. A fachada continua responsável pela captura do ambiente e do perfil, pela criação da sessão e pelo worker. O descarte ocorre na ordem mecanismo JavaScript, sessão e orçamento. A revisão confirmou a sequência de escrita humana, confirmação, auditoria de envio, despacho e auditoria de conclusão.

Depois da extração, o build serial Windows passou sem avisos ou erros. Os 40 unitários passaram novamente. Duas integrações com LiteDB sintético validaram a recuperação persistida de Script e Agregação como Texto. A prova de saída usa caracteres de `string.Length`, a mesma unidade do orçamento vigente. Os valores de memória e recursão foram conferidos no código, sem teste de estresse nesses tetos. A execução focada usou sessões simuladas e arquivos locais descartáveis.

**Rastreabilidade local posterior** `oc-07-008-after-build.log`, `oc-07-008-after-unit.trx` e `oc-07-008-legacy-integration.trx` em `tmp/oc07-validation`.

## Fechamento da fase 07

O restore bloqueado e o build completo da solução passaram no Windows e em um snapshot independente no Ubuntu WSL, ambos com o SDK .NET 10.0.405. Os builds terminaram com zero avisos e erros.

| Projeto ou seleção | Windows | Ubuntu WSL |
| --- | ---: | ---: |
| UnitTests | 4.077 aprovados, 20 ignorados | 4.077 aprovados, 20 ignorados |
| Infrastructure.Agents.Tests | 403 aprovados | 403 aprovados |
| Guardas de arquitetura, persistência, privacidade e recuperação em IntegrationTests | 60 aprovados | 60 aprovados |

A seleção manual incluiu proprietário único do LiteDB, sessões, gravação protegida e recuperação de checkpoints. As execuções filtraram modelos reais e a seleção de integração excluiu MongoDB real. A validação nativa de controles visuais e os ensaios com MongoDB real permanecem no escopo da fase 12.

**Rastreabilidade do lote** `oc-07-final-restore.log`, `oc-07-final-build.log` e `oc-07-final-*.trx` em `tmp/oc07-validation`. Saída Linux em `tmp/oc-linux-sdk-10.0.405/oc-07-final.log`.
