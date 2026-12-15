# Integridade do arquivo de sessão

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-003](../tasks/fase-02/OC-02-003-proteger-recuperacao-de-sessao.md) · [OC-07-001](../tasks/fase-07/OC-07-001-isolar-banco-local.md) · [OC-07-002](../tasks/fase-07/OC-07-002-proteger-sessao-persistida.md)

Registrar uma única instância proprietária de LiteDB por arquivo. Repositórios usam o acesso compartilhado e não o encerram individualmente. Migrações são aditivas, versionadas e retomáveis. Tratar sessão ilegível como estado de recuperação com gravação automática suspensa.

Ensaiar base antiga, interrupção entre etapas, segunda abertura sequencial e falha concorrente com fechamento. Confirmar erro visível, rascunhos elegíveis e ausência de resultados e credenciais. Recuperar texto e origem legados sem execução.

**Referências na revisão inicial** — [IWorkspaceSessionRepository](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) · [WorkspaceStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceStorageContractTests.cs) · [LiteDbConnectionProfileRepository](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) · [LiteDbConnectionProfileRepositoryTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryTests.cs) · [TextSessionPersistenceTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/TextSessionPersistenceTests.cs).
