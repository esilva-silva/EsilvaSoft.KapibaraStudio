# Fluxo de composição atual

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-001](../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md) · [OC-06-007](../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md)

O [ponto de composição](../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.axaml.cs) registra caminhos, infraestrutura, IA local e agentes. WorkspaceService e WorkspaceViewModel são singletons. A janela recebe o ViewModel do contêiner. O McpServer tem sua própria entrada.

Application concentra 101 interfaces públicas. Infrastructure.System depende dessa camada até para implementar portas de disco. Seguir [referências diretas](../01-Diagnostico/mapa-dependencias.md) e [invariantes](../../MVP/03-arquitetura-e-invariantes.md) antes de inverter qualquer vínculo.

**Referências na revisão inicial** — [App](../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.AgentAccountOperations.cs) · [AppSystemBoundaryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppSystemBoundaryTests.cs) · [WorkspaceService](../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) · [DesktopAgentCompositionTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/DesktopAgentCompositionTests.cs).
