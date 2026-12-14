# Fechamento das assinaturas

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-001](../tasks/fase-03/OC-03-001-mapear-contratos.md) · [OC-03-004](../tasks/fase-03/OC-03-004-extrair-tipos.md) · [OC-04-001](../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md)

O piloto move IAppUpdateStorage, IAppUpdateStaging, AppUpdateInstallation, AppUpdateAvailability e StagedAppUpdate. Conservar em Core AppVersion, AppUpdateRelease e LinuxPackageManager. Stream, CancellationToken e IDisposable fazem parte do contrato de preparação. Descartar sem commit precisa limpar só o pacote da operação.

IAppUpdateService.DownloadAsync ainda recebe ApplicationOperationScope. Seu construtor interno recebe ApplicationOperationService. Mantenha ambos em Application até oferecer uma porta mínima de token e progresso. Não introduza uma referência de Updates.Abstractions de volta a Application. Revise assinaturas aninhadas, constraints e argumentos opcionais.

**Referências na revisão inicial** — [IAppUpdateStorage](../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateStorage.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) · [IAppUpdateStaging](../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateStorage.cs) · [ApplicationOperationScope](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationScope.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs).
