# OC-08-001 — Composição e foco na janela principal

[Ficha](../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md) · [Fase 08](../09-Fases/fase-08.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Ação | Destinatário | Resultado Headless |
| --- | --- | --- |
| Abrir Conexões pela janela principal | Modal pertencente à janela | A busca recebe foco. |
| Pressionar Esc durante a execução simulada | Modal e botão Conexões | O modal fecha, o foco volta ao botão e a consulta continua ativa até o cancelamento pelo teste. |
| Pressionar Ctrl+Tab | Abas do workspace | A aba ativa muda durante o cenário com dois editores. |
| Pressionar F6 nas duas direções | Editor e Explorer | O foco alcança a área de texto e volta ao nó selecionado. A seleção e o nome acessível do nó continuam corretos. |
| Abrir diálogo destrutivo | Ações de confirmação | O foco inicial destaca Cancelar. A fixture também exercita as letras de atalho e Esc. |

Terra e Sol confirmaram que janela, diálogo e foco já pertencem à View. A janela integra o `WorkspaceViewModel` e os coordenadores de interface. A fachada `MainWindowViewModel` usada nas ferramentas mantém os comandos e o estado. A revisão confirmou essa fronteira sem necessidade de mudar o código. [Janela principal](../../../src/EsilvaSoft.KapibaraStudio.Desktop/MainWindow.axaml.cs) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceRenderingTests.cs)

Três testes passaram, sem falhas ou ignorados. Foram inspecionados PNGs reais do workspace claro e escuro no tamanho mínimo, do workspace claro em escala 2×, do editor com fonte 20, do modal Conexões escuro, do formulário claro e escuro, do diálogo destrutivo escuro e do diálogo de fechamento de aba claro. O Explorer aparece à esquerda e o editor acima dos resultados. As ações de salvar, fechar e voltar ficam visíveis no formulário com rolagem local. O rótulo longo do perfil no Explorer e o resumo do limite aparecem truncados na dimensão mínima. A revisão responsiva deve reavaliar os dois casos. [OC-08-007](../tasks/fase-08/OC-08-007-validar-layout-responsivo.md)

O teclado do desktop nativo, IME, leitor de tela e a matriz de idiomas ainda precisam de evidência própria. O modal Conexões isolado gerou PNG no tema escuro. O formulário gerou PNG nos dois temas.

**Rastreabilidade local** `tmp/oc07-validation/oc-08-001-rendering.trx`. PNGs abaixo de `kapibara-ui-validation/ui-evidence` em `render-6d2bea15bac64ce0b5988b4af1db9623` e `render-d851ad915dd14c77b0c42eeca61e3180`.
