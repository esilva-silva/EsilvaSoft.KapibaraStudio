# OC-06-007 — Composição e descarte das abas

[Ficha](../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md) · [Fase 06](../09-Fases/fase-06.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

| Comportamento | Referência e consequência |
| --- | --- |
| Serviço de aplicação compartilhado | `App` registra `WorkspaceService` como singleton. A composição da fixture usa as extensões de infraestrutura e resolve uma única instância, compartilhada pelas duas abas criadas com `NewTabCommand`. |
| Estado de solicitação por aba | As duas abas usam os serviços compartilhados e mantêm chaves e tokens de prefixo distintos. Ao fechar A com a solicitação pendente, só A é cancelada e rejeita a resposta atrasada. B entrega o resultado e conserva sua chave até o descarte do contêiner. |
| Remoção das inscrições | O teste observa que mudança de apresentação de A deixa de atualizar o Workspace. B ainda notifica sua escolha. A remoção de `DraftChanged` foi conferida na fonte, pois a fixture não inicializa a persistência de sessão. |

O cenário substitui apenas os provedores das duas respostas por dublês depois de verificar a identidade dos registros. A composição resolve os serviços reais de infraestrutura do Workspace com armazenamento de segredos em memória e arquivo descartável. A prova não inicializa a persistência nem executa MongoDB ou providers externos.

O baseline da fixture teve três integrações válidas. Após adicionar o teste, passaram as quatro integrações de composição, 16 casos de autocomplete tradicional e as 15 guardas. O build do projeto IntegrationTests passou com zero avisos e erros. A medição explícita de latência permaneceu sem execução. A inspeção do PNG Headless claro a 960 pixels confirmou a lista ancorada no cursor, a seleção e o detalhe. Sol revisou os registros e o descarte. O recorte confirmou o comportamento existente, sem exigir alteração de produção.

[Composição no Desktop](../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.axaml.cs) · [Ligações de cada aba](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabOperations.cs) · [Prova da composição](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs)

**Rastreabilidade local** `oc-06-007-build.log` e `oc-06-007-integration.trx` em `tmp/oc06-preparacao`. Os artefatos locais de execução não entram no Git.
