# Parciais e aninhamento

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-003](../tasks/fase-00/OC-00-003-identificar-parciais-manuais.md) · [OC-05-007](../tasks/fase-05/OC-05-007-recompor-parciais-de-persistencia.md) · [OC-05-008](../tasks/fase-05/OC-05-008-recompor-parciais-de-interface.md) · [OC-05-009](../tasks/fase-05/OC-05-009-recompor-parciais-de-agentes.md)

O agrupamento abaixo usa projeto e nome simples. É uma triagem. Antes de extrair, resolver namespace, aridade, configuração e geradores. Somar trechos mede dimensão, não complexidade.

| Grupo candidato | Partes | Linhas nas declarações |
| --- | --- | --- |
| Application / AgentRuntime | 4 | 2408 |
| Application / AgentToolLiteralEjson | 2 | 789 |
| Application / AgentToolRegistry | 10 | 3401 |
| Desktop / App | 5 | 521 |
| Desktop / MainWindow | 5 | 851 |
| Desktop / AgentChatViewModel | 8 | 3644 |
| Desktop / AutocompleteSettingsViewModel | 5 | 1091 |
| Desktop / LocalizationViewModel | 3 | 2699 |
| Desktop / MainWindowViewModel | 19 | 4249 |
| Desktop / WorkspaceTabViewModel | 8 | 1349 |
| Desktop / WorkspaceViewModel | 9 | 1427 |
| Desktop / WorkspaceTabView | 7 | 1741 |
| Infrastructure.Agents / ClaudeAgentSession | 3 | 969 |
| Infrastructure.Agents / ClaudeCodeAgentSession | 2 | 1036 |
| Infrastructure.Agents / OpenAiAgentSession | 2 | 752 |
| Infrastructure.System / LiteDbConnectionProfileRepository | 23 | 3581 |
| Infrastructure / MongoAgentWriteSource | 3 | 744 |

Em produção, 192 tipos aninhados declaram private. Extrair captura de estado por parâmetros mínimos. Em AgentRuntime separar identidades de sessão e chamada. Em LiteDB passar o acesso já aberto. Conferir cada ocorrência marcada com ↳ no [inventário](inventario-classes.md).

**Referências na revisão inicial** — [LiteDbConnectionProfileRepository](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/LiteDbConnectionProfileRepository.cs) · [LiteDbConnectionProfileRepositoryTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbConnectionProfileRepositoryTests.cs) · [LiteDbTeardownDiagnosticsTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LiteDbTeardownDiagnosticsTests.cs) · [MainWindowViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/MainWindowViewModel.cs) · [WorkspaceRenderingTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceRenderingTests.cs) · [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryGateTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryGateTests.cs).
