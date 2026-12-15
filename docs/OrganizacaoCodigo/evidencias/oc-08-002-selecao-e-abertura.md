# OC-08-002 — Seleção e abertura no Explorer

[Ficha](../tasks/fase-08/OC-08-002-isolar-navegacao-do-explorer.md) · [Fase 08](../09-Fases/fase-08.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Ação | Destinatário | Comportamento observado |
| --- | --- | --- |
| Expandir o primeiro banco | Árvore do Explorer | Carrega os nomes das coleções. O banco vizinho mantém o marcador de expansão pendente. |
| Selecionar clientes e depois pedidos | Painel de detalhes | As estatísticas de clientes ficam retidas no dublê, que ignora o cancelamento. Pedidos publica suas estatísticas e definição. |
| Abrir pedidos | Nova aba Console | A nova aba recebe o rascunho. Até a abertura, a aba original segue ativa. Depois, conserva perfil, banco e coleção de origem. |
| Liberar a resposta anterior de clientes | Painel de detalhes | Os detalhes continuam em pedidos. Nenhuma chamada de consulta a documentos aparece na fila observada. |

O dublê registra todas as chamadas durante o cenário de expansão, seleção e abertura. A prova permite apenas nomes de coleção, estatísticas e definição. O build acumulado e o caso ampliado passaram. Sol confirmou a separação entre a seleção, o carregamento da árvore e a abertura da aba. Terra conferiu a fila e as asserções. A fronteira está preservada pelo código existente.

A contagem começa após a conexão inicial. O cenário abre pedidos e suspende clientes na chamada de estatísticas, antes da definição. Essa seleção de testes não cobre foco nativo nem MongoDB real. [Teste](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs)

**Rastreabilidade local** `tmp/oc07-validation/oc-08-002-before.trx` e `oc-08-002-003-006-baseline-build.log` na mesma pasta.
