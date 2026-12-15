# Guardas de dependência e organização

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-006](../tasks/fase-02/OC-02-006-criar-guarda-de-dependencias.md) · [OC-02-007](../tasks/fase-02/OC-02-007-criar-guarda-de-tipos-por-arquivo.md) · [OC-12-001](../tasks/fase-12/OC-12-001-reconciliar-grafo-final.md)

Avaliar projetos e assemblies para cada contexto extraído. Seguir assinaturas públicas até os tipos de folhas. Complementar a análise semântica com Roslyn para arquivos com múltiplos tipos, aninhamento e partial manual. Conservar a análise de toda declaração escrita à mão. Conferir separadamente os nomes CLR e a visibilidade das oito identidades públicas aprovadas. [ADR-OC-003](../08-Decisoes/ADR-OC-003.md)

Adicionar casos sintéticos aceitos e recusados e uma lista de dívida inicial que só diminui. Atualizar guardas por caminho de forma que continuem a examinar todas as origens. UnitSystemBoundaryIntegrationTests continua manual antes de push ou release.

**Referências na revisão inicial** — [IAgentRuntime](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentRuntime.cs) · [AgentArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs) · [ApplicationLanguage](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) · [UnitSystemBoundaryIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs) · [IAutocompleteService](../../../src/EsilvaSoft.KapibaraStudio.Application/IAutocompleteService.cs) · [AutocompleteArchitectureTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AutocompleteArchitectureTests.cs).
