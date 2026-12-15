# OC-08-003 — Ciclo de execução por aba

[Ficha](../tasks/fase-08/OC-08-003-isolar-execucao-por-aba.md) · [Fase 08](../09-Fases/fase-08.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

O build Windows passou com zero avisos e erros. A seleção de onze unitários teve nove aprovações e reproduziu dois defeitos em um adaptador sintético.

| Cenário | Comportamento anterior observado |
| --- | --- |
| Abas A e B iniciam requisições independentes. A é descartada e responde depois de B. | O descarte de A deixa seu token ativo. A resposta tardia publica resultados, histórico, snapshot do agente e sucesso de A. A aba B termina normalmente. |
| Um assinante do evento síncrono de início remove a aba antes do despacho. | A operação ainda alcança o adaptador, publica snapshot e termina como sucesso. |

A prova registra tokens, histórico do repositório em memória, origem de B e estados do centro de operações. Os dublês usam esperas limitadas e nenhuma conexão externa. [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceTabExecutionLifetimeTests.cs) · [ViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs)

**Rastreabilidade local** `tmp/oc07-validation/oc-08-003-before.trx` e `oc-08-002-003-006-baseline-build.log` na mesma pasta.

## Correção e aceite

O descarte idempotente sinaliza os tokens de execução e renderização daquela aba. O código revalida o estado após a publicação síncrona de início e antes de publicar resultados, histórico ou snapshot. O identificador da execução impede a publicação do snapshot anterior se um assinante iniciar outra consulta ao observar a aba ociosa. O teste dessa reentrada foi acrescentado após a caracterização.

| Sequência | Resultado após o recorte |
| --- | --- |
| A é descartada, B termina e A responde tarde | O token de A é cancelado. A termina como cancelada sem os dados da resposta em seus resultados, histórico ou snapshot. B publica seus próprios dados. |
| Remoção durante o evento de início | Nenhuma chamada chega ao adaptador, a operação termina como cancelada e nenhum snapshot é criado. |
| Assinante inicia outra execução ao voltar para o estado ocioso | A execução anterior deixa de publicar seu snapshot no intervalo da nova. A nova preserva seus dados e identificador. |

O build passou sem avisos ou erros. A seleção aprovou 31 unitários e 20 integrações de localização e arquitetura. A revisão de Sol confirmou que a captura antecede o início, que cada execução libera suas referências e que a publicação parcial permitida do Console conserva a semântica anterior. Se um assinante de conclusão lançar, a execução libera a referência ao token e a aba volta ao estado ocioso. Nesse caminho excepcional, a etapa posterior de reaplicar UUID e publicar o snapshot é interrompida. Um cancelamento pode ocorrer após uma escrita já despachada, sem garantia de rollback.

**Rastreabilidade posterior** `oc-08-003-004-005-build.log`, `oc-08-003-after.trx` e `oc-08-003-after-integration.trx` em `tmp/oc07-validation`.
