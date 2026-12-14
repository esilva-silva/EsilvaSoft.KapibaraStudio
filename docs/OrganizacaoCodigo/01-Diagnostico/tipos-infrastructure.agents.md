# Declarações em Infrastructure.Agents

[Inventário](inventario-classes.md) · [Infrastructure.Agents](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.Agents/EsilvaSoft.KapibaraStudio.Infrastructure.Agents.csproj) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md)

Linhas Roslyn por arquivo na revisão inicial. O prefixo ↳ indica aninhamento, o asterisco indica modificador partial. A posição após @ é a linha da declaração. Um traço indica ausência de tipos na configuração analisada.

| Caminho relativo ao projeto | Linhas | Declarações |
| --- | --- | --- |
| AgentProviderServiceCollectionExtensions.cs | 204 | AgentProviderServiceCollectionExtensions @18 |
| Anthropic/ClaudeAgentAvailability.cs | 50 | ClaudeAgentUnavailableReason @6, ClaudeAgentAvailability @27, ClaudeProviderUnavailableException @34 |
| Anthropic/ClaudeAgentProvider.cs | 283 | ClaudeAgentProvider @16, ↳ CredentialLease @195 |
| Anthropic/ClaudeAgentProviderOptions.cs | 136 | ClaudeAgentProviderOptions @10, ClaudeAgentBudget @65 |
| Anthropic/ClaudeAgentSession.Stream.cs | 450 | ClaudeAgentSession* @12, ↳ RoundStop @14, ↳ BlockKind @25, ↳ BlockState @34, ↳ ToolCallState @47, ↳ RoundResult @50 |
| Anthropic/ClaudeAgentSession.Turn.cs | 327 | ClaudeAgentSession* @10, ↳ PreparedTurn @67, ↳ TurnUsage @320 |
| Anthropic/ClaudeAgentSession.cs | 229 | ClaudeAgentSession* @15, ↳ TurnContext @179, ↳ PendingToolCall @224 |
| Anthropic/ClaudeErrorCodes.cs | 47 | ClaudeErrorCodes @9, ToolErrorPayload @41, ClaudeJsonContext* @45 |
| Anthropic/ClaudeToolCatalog.cs | 92 | ClaudeToolDefinition @7, ClaudeToolCatalog @14 |
| ClaudeCode/ClaudeCodeAccountCommands.cs | 4 | ClaudeCodeAccountCommandResult @4 |
| ClaudeCode/ClaudeCodeAgentProvider.cs | 525 | ClaudeCodeAgentProvider @16, ↳ Availability @265, ↳ WorkspaceRequest @270, ↳ InstallationKey @521, ↳ InstallationCacheEntry @523 |
| ClaudeCode/ClaudeCodeAgentProviderOptions.cs | 153 | ClaudeCodeAgentProviderOptions @10 |
| ClaudeCode/ClaudeCodeAgentSession.Turn.cs | 627 | ClaudeCodeAgentSession* @11 |
| ClaudeCode/ClaudeCodeAgentSession.cs | 478 | ClaudeCodeTurnSummary @12, ClaudeCodeSessionContext @39, ClaudeCodeAgentSession* @58, ↳ TurnInput @387, ↳ TurnContext @398 |
| ClaudeCode/ClaudeCodeAuthStatus.cs | 205 | ClaudeCodeAuthKind @6, ClaudeCodeAuthStatus @39 |
| ClaudeCode/ClaudeCodeCommandLine.cs | 281 | ClaudeCodeWorkingDirectoryKind @8, ClaudeCodeLaunchProfile @18, ClaudeCodeCommandLine @46 |
| ClaudeCode/ClaudeCodeDebugLog.cs | 87 | — |
| ClaudeCode/ClaudeCodeErrorCodes.cs | 123 | ClaudeCodeErrorCodes @7, ClaudeCodeUnavailableReason @76, ClaudeCodeUnavailableException @96 |
| ClaudeCode/ClaudeCodeInstallation.cs | 28 | ClaudeCodeInstallationState @5, ClaudeCodeInstallation @21 |
| ClaudeCode/ClaudeCodeLineReader.cs | 147 | ClaudeCodeLineReader @10, LineReadKind @137, LineRead @146 |
| ClaudeCode/ClaudeCodeStreamTranslator.cs | 607 | TranslationKind @8, TranslationStep @22, ClaudeCodeResultInfo @32, ClaudeCodeStreamTranslator @54 |
| ClaudeCode/ClaudeCodeTurnSetup.cs | 225 | ClaudeCodeTurnSetup @12 |
| ClaudeCode/ClaudeCodeVersion.cs | 67 | ClaudeCodeVersion @10 |
| ClaudeCode/ClaudeCodeWorkspacePolicy.cs | 266 | ClaudeCodeWorkspaceRejection @5, ClaudeCodeProtectedArea @32, ClaudeCodeProtectedRelation @50, ClaudeCodeWorkingDirectoryPreview @68, ClaudeCodeWorkspacePolicy @85, ↳ Evaluation @177 |
| Codex/CodexAccountProtocol.cs | 297 | CodexAccountProtocol @9, CodexChatGptAccount @296 |
| Codex/CodexAppServerAccountFlow.cs | 284 | CodexSubscriptionState @6, CodexSubscriptionStatus @8, CodexBrowserLogin @11, CodexAppServerAccountFlow @17 |
| Codex/CodexSubscriptionAgentProvider.cs | 565 | CodexSubscriptionAgentProvider @13, CodexSubscriptionAgentProviderOptions @207, ICodexAppServerConnection @210, CodexAppServerConnection @219, CodexSubscriptionAgentSession @229 |
| CodexAppServer/CodexAppServerJsonRpcTransport.cs | 400 | CodexAppServerInboundMessage @10, CodexAppServerRpcException @13, CodexAppServerJsonRpcTransport @22 |
| CodexAppServer/CodexAppServerTransportOptions.cs | 16 | CodexAppServerTransportOptions @4 |
| Copilot/CopilotAccountCommandResult.cs | 7 | CopilotAccountCommandResult @6 |
| Copilot/CopilotSessionErrorClassifier.cs | 27 | CopilotSessionErrorClassifier @9 |
| Copilot/CopilotSubscriptionAgentProvider.cs | 392 | CopilotSubscriptionAgentProvider @14, ↳ InjectedAccountCommands @69, CopilotAccountState @381, CopilotAccountStatus @391 |
| Copilot/CopilotSubscriptionAgentSession.cs | 979 | CopilotSubscriptionAgentSession @14, ↳ ActiveTurn @831 |
| OpenAi/OpenAiAgentAvailability.cs | 106 | OpenAiAgentUnavailableReason @3, OpenAiCapabilityEvidence @34, OpenAiAgentCapabilities @48, OpenAiAgentAvailability @74, OpenAiAgentUnavailableException @85 |
| OpenAi/OpenAiAgentProvider.cs | 246 | OpenAiAgentProvider @20 |
| OpenAi/OpenAiAgentProviderOptions.cs | 106 | OpenAiAgentProviderOptions* @11 |
| OpenAi/OpenAiAgentSession.Turn.cs | 529 | OpenAiAgentSession* @9, ↳ TurnBudget @503, ↳ CallBuilder @516, ↳ ProposedCall @523, ↳ RoundOutcome @526 |
| OpenAi/OpenAiAgentSession.cs | 246 | OpenAiAgentSession* @14, ↳ TurnInput @184, ↳ PendingCall @188, ↳ ActiveTurn @194 |
| OpenAi/OpenAiFailureCodes.cs | 72 | OpenAiFailureCodes @10 |
| OpenAi/OpenAiToolCatalog.cs | 92 | OpenAiToolCatalog @13 |
