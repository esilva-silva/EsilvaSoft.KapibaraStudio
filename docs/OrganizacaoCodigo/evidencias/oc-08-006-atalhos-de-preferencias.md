# OC-08-006 — Atalhos e saída de Preferências

[Ficha](../tasks/fase-08/OC-08-006-preservar-preferencias-e-atalhos.md) · [Fase 08](../09-Fases/fase-08.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Ação | Destinatário | Resultado Headless |
| --- | --- | --- |
| Ctrl+F com foco no botão Fechar | Busca de Preferências | A caixa de pesquisa recebe foco. |
| Enter com resultado de identificadores | Navegação interna | A página Identificadores abre com o resultado destacado. |
| Esc com pesquisa ativa | Caixa de pesquisa | A busca é limpa. A janela e a edição local permanecem abertas. |
| Esc com busca vazia e edição pendente | Confirmação de fechamento | O diálogo da janela é aberto. Esc no diálogo equivale a Cancelar e preserva a edição. |
| Salvar, Descartar ou Cancelar | Modelo de configurações e janela | A prova existente cobre falha de gravação, salvamento bem-sucedido e descarte. As preferências aplicadas imediatamente têm prova própria. |

A prova nova confirma a sequência de teclado implementada pelo código existente. Ela aguarda o fechamento do diálogo pelo evento da janela, com espera limitada. O primeiro build revelou o nome incorreto do valor da tecla física no teste. Após corrigir para `PhysicalKey.F`, o build passou com zero avisos e erros. Seis testes passaram. Sol conferiu a sequência, o vínculo do modal e o escopo de Preferências.

Terra inspecionou `prefs-General-pt-BR-Light-960-100.png` e `prefs-Autocomplete-pt-BR-Dark-960-100.png`. A busca, o botão Fechar e os controles do rodapé estão visíveis. Autocomplete tem rolagem local e Salvar visível. As duas imagens não demonstram a interação com a confirmação nem a matriz completa de idiomas. Teclado nativo, IME e leitor de tela requerem provas próprias. [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/PreferencesWindowTests.cs) · [View](../../../src/EsilvaSoft.KapibaraStudio.Desktop/PreferencesWindow.axaml.cs)

**Rastreabilidade local** `tmp/oc07-validation/oc-08-006-before.trx` e `oc-08-002-003-006-baseline-build.log` na mesma pasta. PNGs em `kapibara-ui-validation/ui-evidence/render-d804e28e1fb24711a77c0f4f59afcf2e`.
