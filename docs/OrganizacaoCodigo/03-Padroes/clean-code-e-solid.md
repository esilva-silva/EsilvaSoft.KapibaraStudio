# Aplicação de SOLID

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-004](../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md) · [OC-06-007](../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md)

Separar catálogo, autorização e execução por motivos de mudança distintos. Adicionar provider pelo contrato vigente. Todo substituto deve conservar recusa, cancelamento e descarte. Dividir portas por consumidor quando um cliente precisa conhecer capacidades que nunca utiliza.

Um adaptador de disco depende do contrato do caso de uso. Resolver implementações no contêiner. Antes de compartilhar duas validações parecidas comparar política, origem da autorização e reação à falha. Sem equivalência, manter regras distintas.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) · [WorkspaceService](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) · [DesktopAgentCompositionTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs).
