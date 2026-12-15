# OC-08-004 — Edição cancelada no modal de Conexões

[Ficha](../tasks/fase-08/OC-08-004-separar-edicao-de-conexoes.md) · [Fase 08](../09-Fases/fase-08.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Ação | Destinatário | Comportamento observado |
| --- | --- | --- |
| Iniciar consulta sintética e abrir Conexões pelo botão principal | Aba e modal da janela proprietária | O dublê retém a execução. O modal abre como janela filha. |
| Selecionar perfil e editar dois campos | Formulário | Os valores editados ficam nos campos do editor antes de Salvar. |
| Pressionar Esc | Modal e janela principal | O modal fecha, o foco volta ao invocador e a mesma aba preserva perfil, banco e coleção. O token da consulta permanece ativo. |
| Liberar a resposta | Aba proprietária | A única consulta chega ao fim na aba de origem. O perfil salvo permanece igual e o armazenamento sintético de segredos está vazio. |

Dois testes da fixture passaram com as dependências estabilizadas. Terra conferiu que `ConnectionsViewModel` sincroniza a seleção com o editor e que a gravação depende do comando Salvar. O código existente já mantém o formulário separado do perfil salvo. A prova de F6 e os PNGs do formulário estão no registro da composição. [OC-08-001](oc-08-001-composicao-e-foco.md)

O caso de Esc usa dois campos do formulário e execução sintética. Ele não mede cada propriedade do editor ou a seleção do Explorer nem exercita MongoDB ou janela nativa. [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/ProfileEditorIntegrationTests.cs)

**Rastreabilidade local** `tmp/oc07-validation/oc-08-004-before.trx` e `oc-08-003-004-005-build.log` na mesma pasta.
