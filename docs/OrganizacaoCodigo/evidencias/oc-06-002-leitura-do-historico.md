# OC-06-002 — Política de leitura do histórico

[Ficha](../tasks/fase-06/OC-06-002-isolar-historico-de-consultas.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Tipo | Entrada e saída | Fronteira e consumidores |
| --- | --- | --- |
| `QueryHistoryEntry` | Perfil opcional, `MongoQuery` e instante geram o registro de domínio | A apresentação converte o instante para hora local. O registro conserva o instante e reconstrói as opções da consulta. |
| `IQueryHistoryRepository` e `WorkspaceService` | Perfil, limite e token retornam registros. O salvamento recebe o registro e o token. | O Workspace mantém a operação acompanhada da leitura e encaminha argumentos. Interface e valor padrão público permanecem compatíveis. |
| `QueryHistoryReadPolicy` | Limite solicitado, padrão 50 e intervalo de 1 a 200 | A regra interna do Core valida o limite sem I/O. |
| `LiteDbQueryHistory` | Perfil e limite retornam registros do arquivo local | Valida sincronamente antes de acessar o banco. Filtra por perfil, ordena por `ExecutedAtUtc` e limita o resultado. A gravação mantém o upsert pelo identificador. |
| `LiteDbConnectionProfileRepository` | Fachada que expõe os repositórios e o ciclo de vida de acesso | Uma instância em DI controla o arquivo. A coleção existente e a conversão de datas permanecem intactas. |
| `WorkspaceTabHistory` e `WorkspaceTabViewModel` | Perfil e preferência governam a leitura e a gravação | Preservam os opt-outs e a publicação na aba de origem. |

O limite pertence à leitura. Os registros continuam persistidos segundo o comportamento existente. A extração preservou a exceção síncrona e o argumento `maximum`, sem migração de documentos.

A caracterização com arquivo sintético reabriu o mesmo banco em `pt-BR` e `en-US`, nos dois sentidos e com um proprietário de cada vez. Consultas idênticas em perfis diferentes mantiveram associação, conteúdo e instante. Os relógios locais têm ordem inversa em relação à UTC. O máximo de um item por perfil confirmou que o filtro vem antes do limite. Os limites 0 e 201 confirmaram a rejeição síncrona. O build de IntegrationTests passou com zero avisos e erros e aprovou 27 casos antes da extração.

[Política de leitura](../../../src/EsilvaSoft.KapibaraStudio.Core/QueryHistoryReadPolicy.cs) · [Adaptador LiteDB](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/Persistence/LiteDbQueryHistory.cs) · [Caracterização de instantâneo](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbQueryHistoryInstantTests.cs)

## Aceite

Astra conferiu o valor padrão 50 nos metadados das assinaturas públicas, a validação síncrona, as duas culturas, a ordem UTC, o proprietário LiteDB e o opt-out da aba. O build Windows da solução passou com zero avisos e erros. Foram aprovadas 42 integrações, incluindo os 27 casos da caracterização e as 15 guardas de organização e isolamento. Também passaram 17 unitários selecionados de histórico e execução da aba. A prova usa troca de cultura e offsets explícitos no dado persistido.

**Rastreabilidade local** oc-06-002-before-integration.trx, oc-06-002-after-integration.trx, oc-06-002-after-unit.trx e oc-06-002-solution-build.log em `tmp/oc06-preparacao`. Os artefatos locais de execução não entram no Git.
