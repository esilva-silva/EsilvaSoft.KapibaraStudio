# Caracterização e comportamento

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-001](../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md) · [OC-02-002](../tasks/fase-02/OC-02-002-proteger-isolamento-de-abas.md) · [OC-03-002](../tasks/fase-03/OC-03-002-caracterizar-comportamento.md)

Começar com uma entrada pequena e uma decisão pública. Para versões comparar release compatível, anterior e artefato de plataforma diferente. Para duas abas usar barreiras para controlar qual requisição completa primeiro. Observar resultados e efeitos, sem replicar o algoritmo de produção.

Em atualização testar resposta válida, pacote vazio, hash divergente e cancelamento após criar o stream. O observador registra se commit ocorreu com stream fechado. Incluir uma variação que falharia caso a checagem fosse retirada.

**Referências na revisão inicial** — [AppVersion](../../../src/EsilvaSoft.KapibaraStudio.Core/AppVersion.cs) · [AppUpdateSelectorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateSelectorTests.cs) · [WorkspaceTabViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [GitHubAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/GitHubAppUpdateService.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs).
