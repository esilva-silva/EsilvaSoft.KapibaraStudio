# Snapshots e nulabilidade

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-06-001](../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md) · [OC-04-004](../tasks/fase-04/OC-04-004-separar-contratos-de-sessao.md)

Usar dados imutáveis nas fronteiras assíncronas. Um record não protege o conteúdo de listas mutáveis. Copiar apenas os valores necessários, inclusive opções de representação. Não copiar documentos ou resultados para sessão.

Dar sentido explícito à ausência. GetStagedUpdate pode devolver null quando não há pacote. Falha de leitura exige caminho próprio. Testar ausência, entrada vazia, dado inválido e alteração posterior da coleção de origem antes de adicionar supressões.

**Referências na revisão inicial** — [WorkspaceService](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [IWorkspaceSessionRepository](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) · [WorkspaceSessionPersistencePolicyTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceSessionPersistencePolicyTests.cs).
