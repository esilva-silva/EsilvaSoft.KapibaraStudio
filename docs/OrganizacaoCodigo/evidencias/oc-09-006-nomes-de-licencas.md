# OC-09-006 — Nomes acessíveis na janela de licenças

[Ficha](../tasks/fase-09/OC-09-006-atualizar-nomes-acessiveis.md) · [Fase 09](../09-Fases/fase-09.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

A prova abre a janela de licenças a 560×420 em pt-BR, registra os avisos técnicos e troca para inglês com a mesma janela aberta. O título da janela, o título e texto visíveis, o comando Fechar e os nomes acessíveis do botão e da região de avisos permanecem em português no código anterior. O fixture também prevê as trocas para espanhol e chinês e o retorno a português.

O build passou sem avisos ou erros. Nove integrações passaram e a prova nova reproduziu a falha de atualização. Os avisos técnicos são conferidos pelas propriedades expostas à automação e incluem os nomes e links distribuídos com o aplicativo. [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LocalizationUiTests.cs) · [Janela de licenças](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ThirdPartyLicensesWindow.axaml)

**Rastreabilidade local** `oc-09-006-before-build.log` e `oc-09-006-before.trx` em `tmp/oc09-validation`.

## Correção e aceite

O título, a descrição, o texto do botão e os nomes acessíveis da área de avisos e de Fechar usam bindings de idioma. A leitura e renderização dos avisos ocorrem na construção da janela. O aviso de arquivo ausente também tem binding e foi conferido por revisão de código. A execução Headless usou os avisos presentes no pacote.

| Ação | Destinatário | Resultado |
| --- | --- | --- |
| Trocar de pt-BR para en, es e zh-CN e voltar a pt-BR | Mesma janela de licenças | Título, descrição, botão e nomes acessíveis acompanham a cultura. |
| Manter a região de avisos aberta | Conteúdo técnico e links | As asserções preservam a sequência de nomes técnicos expostos à automação. |
| Pressionar Esc | Janela de licenças | A janela é fechada. |

O build passou com zero avisos e erros. Passaram 32 integrações, incluindo os testes de localização, workspace e as guardas de arquitetura. Os quatro PNGs inspecionados a 560×420 mostram títulos, descrição e o botão Fechar legíveis. Os avisos ocupam uma região com rolagem local. Os testes confirmam `AutomationProperties.Name`; a jornada com leitor de tela é uma prova nativa da fase 12.

**Rastreabilidade posterior** `oc-09-006-after-build.log` e `oc-09-006-after.trx` em `tmp/oc09-validation`. PNGs `oc-09-006-licenses-{pt-BR,en,es,zh-CN}.png` no diretório `render-23778a41dbcd47f3ba390c45c2fddcfd`.
