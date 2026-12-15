# Recursos e ambientes reais

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-07-001](../tasks/fase-07/OC-07-001-isolar-banco-local.md) · [OC-07-006](../tasks/fase-07/OC-07-006-isolar-retomada-de-importacao.md) · [OC-12-004](../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md)

Separar testes com diretório temporário, LiteDB real de teste, MongoDB descartável e serviços de plataforma. Isolar nomes e proprietários por caso. Para reinício encerrar o primeiro proprietário antes de reabrir o mesmo arquivo. Exercitar entradas anteriores à migração.

Registrar versão do servidor, sistema e pré-condições sem URI ou credencial. Se faltar recurso, registrar bloqueio e cenário restante. Não promover um teste com adaptador falso a homologação real. Seguir a [política oficial](../../MVP/06-validacao-e-evidencias.md).

**Referências na revisão inicial** — [LiteDbConnectionProfileRepository](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) · [LiteDbConnectionProfileRepositoryTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryTests.cs) · [MongoStandaloneDocumentImportService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoStandaloneDocumentImportService.cs) · [ImportCheckpointRecoveryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ImportCheckpointRecoveryTests.cs) · [IWorkspaceSessionRepository](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Workspace.Abstractions/IWorkspaceSessionRepository.cs) · [WorkspaceStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceStorageContractTests.cs).
