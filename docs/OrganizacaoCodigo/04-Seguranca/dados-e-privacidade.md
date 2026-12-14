# Minimização de dados

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-06-005](../tasks/fase-06/OC-06-005-separar-politica-de-schema.md) · [OC-11-001](../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md)

Mapear separadamente exibição, sessão, histórico, contexto do modelo e log. Permissão para exibir um resultado não autoriza copiá-lo para persistência ou para um prompt. Revalidar consentimento e origem antes da entrega de contexto.

Aplicar opt-out geral e por conexão e opt-in de entrada JSON. Simular revogação durante trabalho assíncrono. Confirmar ausência de dados optados fora nos snapshots, chamadas de modelo e diagnósticos com marcadores sintéticos.

**Referências na revisão inicial** — [SchemaLearningService](../../../src/EsilvaSoft.KapibaraStudio.Application/SchemaLearning/SchemaLearningService.cs) · [SchemaLearningCoordinatorPolicyTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/SchemaLearningCoordinatorPolicyTests.cs) · [IAgentContextProvider](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentContextProvider.cs) · [AgentContextProviderRedactionTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentContextProviderRedactionTests.cs).
