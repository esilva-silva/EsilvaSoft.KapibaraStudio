# OC-09-005 — Mensagens de operação ao trocar idioma

[Ficha](../tasks/fase-09/OC-09-005-traduzir-mensagens-de-operacao.md) · [Fase 09](../09-Fases/fase-09.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

| Superfície | Mudança no cenário | Divergência observada no texto |
| --- | --- | --- |
| Barra de operações | Uma consulta sintética já falhou. O idioma muda com a aba aberta. | O estado traduz, mas a descrição terminal continua em português. O registro e o código `TimeoutException` pertencem à mesma execução. |
| Destino da aba | O idioma muda mantendo perfil, banco, coleção e script. | O prefixo do destino muda para inglês e a expressão de seleção do driver continua em português. |
| Modal de permissões | O idioma muda depois de carregar as permissões, mantendo a janela aberta. | A descrição de leitura, o rótulo do item, a lista e o rodapé de consentimento não refletem o idioma novo. |

As três provas começam com as mensagens esperadas em português. Em inglês, foram reproduzidas as falhas de apresentação previstas. Os demais 23 casos da seleção passaram. A compilação Windows terminou sem avisos nem erros. Os testes usam dublês de consulta e de persistência de permissões.

As asserções incluem identidade do terminal, causa técnica da consulta, contadores de chamadas, perfil e destino, seleção do item de permissão e ausência de nova gravação. [Workspace](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceLocalizationRenderingTests.cs) · [Permissões](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentPermissionsResidualUiTests.cs)

**Rastreabilidade local** `oc-09-005-before-build.log` e `oc-09-005-before.trx` em `tmp/oc09-validation`.

## Correção e aceite

A conclusão da execução na aba preserva a descrição histórica e registra uma chave de apresentação junto ao nome do perfil e ao banco capturados. A barra consulta a chave na cultura atual. O descritor fica fora da serialização, preserva a identidade do registro terminal e reapresenta os mesmos dados sem despachar operação.

O rótulo do destino usa as três chaves novas `tabRoutingAutomatic`, `tabRoutingExplicitPrefix` e `tabRoutingUriPrefix`. O perfil mantém a escolha de destino, o valor técnico e a propriedade pública de rótulo anterior. A apresentação usa o host escolhido ou o endpoint sanitizado na configuração direta. Os casos dos três modos confirmaram os destinos originais e nenhuma consulta disparada pela troca de idioma.

O modal de permissões volta a avaliar os textos no evento de idioma enquanto está aberto. O fechamento remove a inscrição. O teste confirma que o item e sua seleção são preservados e que o repositório falso não recebe gravação nem segunda leitura. A primeira inspeção de PNGs revelou que o aviso de pasta ausente seguia em português. A prova ampliada reproduziu as duas asserções desse aviso. O getter passou a resolver sua chave apenas quando a pasta está ausente e preserva o caminho técnico recebido.

Os builds posteriores passaram sem avisos ou erros. Antes do último ajuste passaram 73 unitários da seleção principal e 28 na seleção complementar de execução e recuperação. O pacote final de 41 integrações abrange a interface, os três casos de tradução e as guardas. A integração explícita de catálogo confirmou os 8.676 valores anteriores e três adições por idioma ao final da ordem.

Foram inspecionados PNGs da barra terminal nos quatro idiomas e os quatro PNGs finais do modal. A interface preserva `Synthetic profile › fixture_db`, o código técnico, o script e os nomes das ferramentas. O aviso de pasta ausente acompanha o idioma. Salvar e Fechar continuam visíveis. Os controles individuais das ferramentas ficam na área rolável e são conferidos pelas asserções da fixture. A inspeção Headless cobre a apresentação e as interações dentro do Avalonia. [Descritor](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceOperationCompletionText.cs) · [Permissões](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/AgentPermissionsViewModel.cs)

**Rastreabilidade posterior** `oc-09-005-unit.trx`, `oc-09-005-execution-compat.trx`, `oc-09-005-no-workspace-before.trx`, `oc-09-005-final.trx`, `oc-09-005-snapshot-exact.trx` e `oc-09-005-catalog-delta-exact.log` em `tmp/oc09-validation`. PNGs de terminal em `render-1603f547d764442d99bd1e4762883628` e do modal final em `render-9ba73453f20c4fc4968335f60a4709f6`.
