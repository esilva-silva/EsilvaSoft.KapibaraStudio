# Início e encerramento

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-06-003](../tasks/fase-06/OC-06-003-decompor-acompanhamento-de-operacoes.md) · [OC-07-001](../tasks/fase-07/OC-07-001-isolar-banco-local.md) · [OC-10-003](../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md)

Distinguir vida do aplicativo, conexão, aba, turno e operação. Ao fechar uma aba invalidar a solicitação antes de cancelar e remover assinaturas. No encerramento bloquear novas gerações, aguardar os trabalhadores e só então liberar o runtime.

Preservar a sequência do Desktop após o loop gráfico. Aguardar disponibilidade de providers e descarte assíncrono do contêiner antes de uma eventual atualização pendente. Simular geração em curso com double e verificar uma única liberação do proprietário.

**Referências na revisão inicial** — [ApplicationOperationService](../../../src/EsilvaSoft.KapibaraStudio.Application/ApplicationOperationService.cs) · [WorkspaceBehaviorTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) · [LiteDbConnectionProfileRepository](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) · [LiteDbConnectionProfileRepositoryTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryTests.cs) · [LocalAiModelService](../../../src/EsilvaSoft.KapibaraStudio.Application/LocalAiModelService.cs) · [LocalAiModelServiceTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalAiModelServiceTests.cs).
