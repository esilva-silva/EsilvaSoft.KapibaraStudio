# Inventário sintático de tipos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md) · [OC-05-010](../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md)

Fotografia de 6ce59a7. “Topo múltiplo” conta arquivos com mais de um tipo fora de outros tipos. “Multitipo” inclui também os arquivos com tipos aninhados. “Aninhados” conta declarações individuais. As colunas não devem ser somadas.

| Raiz ou projeto | Arquivos | Declarações | Topo múltiplo | Multitipo | Aninhados | >500 linhas |
| --- | --- | --- | --- | --- | --- | --- |
| eng | 14 | 29 | 4 | 6 | 9 | 0 |
| src | 1023 | 1613 | 183 | 265 | 212 | 33 |
| tests | 578 | 1099 | 36 | 225 | 434 | 39 |
| tools | 114 | 283 | 15 | 61 | 136 | 2 |
| Core | 186 | 268 | 40 | 40 | 2 | 0 |
| Autocomplete.Core | 139 | 186 | 14 | 22 | 21 | 0 |
| LocalAi.Core | 58 | 82 | 11 | 11 | 0 | 0 |
| Application | 242 | 433 | 60 | 78 | 58 | 10 |
| Infrastructure.System | 92 | 146 | 14 | 26 | 29 | 3 |
| Infrastructure | 53 | 87 | 2 | 8 | 32 | 2 |
| Infrastructure.Agents | 40 | 104 | 18 | 26 | 26 | 6 |
| Infrastructure.LocalAi.OnnxAdapter | 31 | 47 | 3 | 9 | 12 | 1 |
| Infrastructure.LocalAi | 0 | 0 | 0 | 0 | 0 | 0 |
| Desktop | 177 | 254 | 21 | 44 | 31 | 11 |
| McpServer | 5 | 6 | 0 | 1 | 1 | 0 |

Os 183 arquivos preliminares deixam de fora 82 arquivos com múltiplos tipos quando se considera o aninhamento. Um arquivo sem declaração pode conter atributos, diretivas ou instruções de nível superior. Ver [método](../evidencias/diagnostico-inicial.md).

## Índices de produção por projeto

[Core](tipos-core.md) · [Autocomplete.Core](tipos-autocomplete.core.md) · [LocalAi.Core](tipos-localai.core.md) · [Application](tipos-application.md) · [Infrastructure.System](tipos-infrastructure.system.md) · [Infrastructure](tipos-infrastructure.md) · [Infrastructure.Agents](tipos-infrastructure.agents.md) · [Infrastructure.LocalAi.OnnxAdapter](tipos-infrastructure.localai.onnxadapter.md) · [Desktop](tipos-desktop.md) · [McpServer](tipos-mcpserver.md)

## Arquivos acima de 500 linhas

| Projeto | Arquivo | Linhas |
| --- | --- | --- |
| Desktop | LocalizationViewModel.cs | 1957 |
| Infrastructure | MongoDatabaseExportImportService.cs | 1932 |
| Application | AgentToolRegistry.cs | 1272 |
| Desktop | AgentChatViewModel.cs | 1029 |
| Application | LocalAiModelService.cs | 981 |
| Infrastructure.Agents | CopilotSubscriptionAgentSession.cs | 979 |
| Desktop | AgentChatViewModel.Conversations.cs | 951 |
| Application | AgentRuntime.Interactions.cs | 905 |
| Application | LocalAgentProvider.cs | 875 |
| Desktop | AgentSettingsViewModel.cs | 855 |
| Application | AgentRuntime.Turn.cs | 704 |
| Infrastructure.System | LiteDbConnectionProfileRepository.SchemaLearning.cs | 696 |
| Application | AgentToolLiteralEjson.cs | 660 |
| Desktop | AgentChatViewModel.Turn.cs | 653 |
| Application | MetadataCache.cs | 652 |
| Desktop | AgentChatItems.cs | 631 |
| Infrastructure.Agents | ClaudeCodeAgentSession.Turn.cs | 627 |
| Infrastructure.System | CopilotVolatileSessionFsStore.cs | 610 |
| Infrastructure.Agents | ClaudeCodeStreamTranslator.cs | 607 |
| Infrastructure.Agents | CodexSubscriptionAgentProvider.cs | 565 |
| Application | AiGenerationPipeline.cs | 562 |
| Application | LineDiff.cs | 550 |
| Infrastructure.System | CopilotPersistentSessionFsStore.cs | 546 |
| Application | AgentToolRegistry.Approve.cs | 543 |
| Desktop | AgentChatPanel.axaml.cs | 536 |
| Desktop | WorkspaceTabView.Autocomplete.cs | 532 |
| Infrastructure.Agents | OpenAiAgentSession.Turn.cs | 529 |
| Infrastructure.Agents | ClaudeCodeAgentProvider.cs | 525 |
| Desktop | LocalizationViewModel.Agents.cs | 524 |
| Infrastructure.LocalAi.OnnxAdapter | OnnxLocalModelRuntime.cs | 523 |
| Desktop | MainWindowViewModel.DatabaseAdmin.cs | 522 |
| Infrastructure | AgentBrokerConnection.cs | 519 |
| Desktop | MainWindowViewModel.Indexes.cs | 512 |

**Referências na revisão inicial** — [ApplicationLanguage](../../../src/EsilvaSoft.KapibaraStudio.Core/ApplicationLanguage.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs) · [IAppUpdateStorage](../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/IAppUpdateStorage.cs) · [UnitSystemBoundaryIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs).
