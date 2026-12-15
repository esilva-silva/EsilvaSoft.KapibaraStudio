# Contratos observáveis entre assemblies

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-002](../tasks/fase-03/OC-03-002-caracterizar-comportamento.md) · [OC-03-006](../tasks/fase-03/OC-03-006-validar-piloto.md) · [OC-04-003](../tasks/fase-04/OC-04-003-separar-seguranca-e-segredos.md)

Aplicar a mesma matriz a implementações substituíveis e ao double de referência. Verificar nulabilidade, posse de recursos, falha, cancelamento e compatibilidade de tipos expostos. Não inferir acesso real a disco a partir de um double.

Na preparação de pacote, comparar descarte antes e depois do commit. Uma segunda transação recusada não deve encerrar a primeira. Para segredos testar ausência separada de indisponibilidade. Usar armazenamento sintético e testar plataforma separadamente.

**Referências na revisão inicial** — [GitHubAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/GitHubAppUpdateService.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) · [IAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateService.cs) · [AppUpdateUiTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AppUpdateUiTests.cs) · [ISecretStore](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Security.Abstractions/ISecretStore.cs) · [SecretStoreContractsTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SecretStoreContractsTests.cs).
