# Falhas com causa e ação de recuperação

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-03-002](../tasks/fase-03/OC-03-002-caracterizar-comportamento.md) · [OC-06-008](../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md)

Distinguir recusa de política, indisponibilidade, timeout, cancelamento solicitado e erro de persistência. Preservar a causa em diagnóstico sanitizado e apresentar ação recuperável. Não capturar exceção ampla para devolver lista vazia quando a sessão falha.

No preparo de atualização, timeout e cancelamento podem descartar o mesmo pacote mas devem continuar distinguíveis. Evitar trocar a falha original por erro de limpeza. Nunca afirmar que uma escrita cancelada foi desfeita.

**Referências na revisão inicial** — [GitHubAppUpdateService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/GitHubAppUpdateService.cs) · [AppUpdateStorageContractTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateStorageContractTests.cs) · [OperationErrorMessages](../../../src/EsilvaSoft.KapibaraStudio.Application/OperationErrorMessages.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs).
