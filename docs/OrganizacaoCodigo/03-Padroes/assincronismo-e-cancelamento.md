# Identidade da solicitação assíncrona

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-002](../tasks/fase-02/OC-02-002-proteger-isolamento-de-abas.md) · [OC-08-003](../tasks/fase-08/OC-08-003-isolar-execucao-por-aba.md) · [OC-11-003](../tasks/fase-11/OC-11-003-verificar-descarte-concorrente.md)

Antes de aguardar, capturar perfil, banco, coleção, texto, opções, aba e identificador da solicitação. Vincular o token da operação apenas aos sinais válidos para ela. Comparar identidade e revisão ao publicar na UI. Liberar assinaturas no fim.

Teste determinístico — suspender A, iniciar B, trocar a seleção, cancelar A, terminar B e só então liberar A. Verificar que B conserva dados e estado, sem atualização após descarte. Reservar async void para eventos com tratamento de falha.

**Referências na revisão inicial** — [WorkspaceTabViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceTabViewModel.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [ApplicationOperationScope](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationScope.cs) · [AgentChatViewModelCancellationRaceTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentChatViewModelCancellationRaceTests.cs).
