# Integridade de pacotes e locks

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-002](../tasks/fase-03/OC-03-002-caracterizar-comportamento.md) · [OC-11-005](../tasks/fase-11/OC-11-005-validar-dependencias-e-publicacao.md)

Conferir [configuração de build](../../../Directory.Build.props), versões centrais e variantes de packages.lock.json. Alterações de referência podem mudar a árvore transitiva. Regenerar deliberadamente só os locks afetados e revalidar com locked-mode em cada ambiente disponível.

Conferir origem, checksum e fechamento do pacote antes da publicação. Uma instalação gerenciada por pacote não prepara substituição. Preservar CopilotSkipCliDownload, licença MIT e o [contrato de distribuição](../../MVP/07-distribuicao-e-suporte.md).

**Referências na revisão inicial** — [GitHubAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/GitHubAppUpdateService.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) · [AppUpdateSelector](../../../src/EsilvaSoft.KapibaraStudio.Core/AppUpdateSelector.cs) · [OnnxRuntimeManagedVersionGuardTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/OnnxRuntimeManagedVersionGuardTests.cs).
