# Declarações em Infrastructure.System

[Inventário](inventario-classes.md) · [Infrastructure.System](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure.System/EsilvaSoft.KapibaraStudio.Infrastructure.System.csproj) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md)

Linhas Roslyn por arquivo na revisão inicial. O prefixo ↳ indica aninhamento, o asterisco indica modificador partial. A posição após @ é a linha da declaração. Um traço indica ausência de tipos na configuração analisada.

| Caminho relativo ao projeto | Linhas | Declarações |
| --- | --- | --- |
| AgentAuthorizationPolicyDocumentCodec.cs | 119 | AgentAuthorizationPolicyDocumentCodec @7 |
| AgentConversationDocumentCodec.cs | 271 | AgentStoredDocumentState @11, AgentConversationDecoded @22, AgentConversationDocumentCodec @38 |
| AgentPersistenceJson.cs | 54 | AgentPersistenceJson @13 |
| AgentProviderPermissionsDocumentCodec.cs | 141 | AgentProviderPermissionsDecoded @9, AgentProviderPermissionsDocumentCodec @19 |
| AgentSchemaSamplingConsentDocumentCodec.cs | 149 | AgentSchemaSamplingConsentDocumentCodec @10 |
| AgentSecretStoreFactory.cs | 17 | AgentSecretStoreFactory @7 |
| AppUpdateInstaller.cs | 343 | AppUpdateInstaller @15 |
| BrokerLocalTransport.cs | 104 | BrokerLocalTransport @8, ↳ ServerInstance @97 |
| ClaudeCode/ClaudeCodeAccountCommands.cs | 130 | ClaudeCodeAccountCommands @5 |
| ClaudeCode/ClaudeCodeExecutableLocator.cs | 182 | ClaudeCodeExecutableState @2, ClaudeCodeExecutableLocator @3, ↳ CandidateMetadata @106 |
| ClaudeCode/ClaudeCodeProbe.cs | 58 | ClaudeCodeProbe @4 |
| ClaudeCode/ClaudeCodeProcess.cs | 284 | ClaudeCodeProcess @14, ↳ BoundedCapture @245 |
| ClaudeCode/LocalClaudeCodeSystem.cs | 64 | LocalClaudeCodeSystem @7 |
| Copilot/CopilotPersistentSessionFsStore.cs | 546 | CopilotPersistentSessionFsStore @15, ↳ SessionState @214, CopilotPersistentSessionFsProvider @527 |
| Copilot/CopilotResourceCleanup.cs | 18 | CopilotResourceCleanup @3 |
| Copilot/CopilotRuntimeSettings.cs | 133 | CopilotRuntimeSettings @7 |
| Copilot/CopilotVolatileSessionFsStore.cs | 610 | CopilotVolatileSessionFsStore @16, ↳ SessionState @116, ↳ FileEntry @131, CopilotVolatileSessionFsProvider @591 |
| Copilot/ICopilotRuntimeClient.cs | 29 | CopilotRuntimeAuthentication @7, ICopilotRuntimeClient @9, ICopilotRuntimeSession @20 |
| Copilot/ICopilotRuntimeResources.cs | 12 | ICopilotRuntimeResources @4 |
| Copilot/ICopilotRuntimeResourcesFactory.cs | 17 | ICopilotRuntimeResourcesFactory @6, LocalCopilotRuntimeResourcesFactory @11 |
| Copilot/ICopilotSessionFsStore.cs | 19 | ICopilotSessionFsStore @6 |
| Copilot/LocalCopilotAccountCommands.cs | 226 | LocalCopilotAccountCommands @12 |
| Copilot/LocalCopilotCliConfiguration.cs | 70 | LocalCopilotCliConfiguration @6 |
| Copilot/LocalCopilotRuntimeResources.cs | 75 | LocalCopilotRuntimeResources @7, ↳ SessionParts @9 |
| Copilot/NativeCopilotExecutableProbe.cs | 37 | NativeCopilotExecutableProbe @6 |
| Copilot/SdkCopilotRuntimeClient.cs | 40 | SdkCopilotRuntimeClient @6, ↳ SdkSession @27 |
| LinuxClientTransportCredentialStore.cs | 24 | LinuxClientTransportCredentialStore @9 |
| LinuxExecutableProbe.cs | 24 | LinuxExecutableProbe @4 |
| LinuxSecretServiceSecretStore.cs | 299 | LinuxSecretServiceSecretStore @16 |
| LiteDbConnectionProfileRepository.AgentAudit.cs | 334 | LiteDbConnectionProfileRepository* @8 |
| LiteDbConnectionProfileRepository.AgentAuthorization.cs | 56 | LiteDbConnectionProfileRepository* @6 |
| LiteDbConnectionProfileRepository.AgentConversations.cs | 381 | LiteDbConnectionProfileRepository* @13 |
| LiteDbConnectionProfileRepository.AgentPrincipals.cs | 411 | LiteDbConnectionProfileRepository* @14, ↳ AgentChannelState @24, ↳ AgentChannelPurpose @30, ↳ AgentChannelDocument @397 |
| LiteDbConnectionProfileRepository.AgentProviderPermissions.cs | 64 | LiteDbConnectionProfileRepository* @11 |
| LiteDbConnectionProfileRepository.AgentSchemaSamplingConsent.cs | 131 | LiteDbConnectionProfileRepository* @6 |
| LiteDbConnectionProfileRepository.Audit.cs | 83 | LiteDbConnectionProfileRepository* @6, ↳ AuditEntryDocument @65 |
| LiteDbConnectionProfileRepository.ConnectionProfiles.cs | 312 | LiteDbConnectionProfileRepository* @7, ↳ ConnectionProfileDocument @270 |
| LiteDbConnectionProfileRepository.ConsoleHistory.cs | 29 | LiteDbConnectionProfileRepository* @6 |
| LiteDbConnectionProfileRepository.CredentialInventory.cs | 111 | LiteDbConnectionProfileRepository* @5 |
| LiteDbConnectionProfileRepository.CredentialMigration.cs | 244 | CredentialMigrationPreparationStatus @6, CredentialMigrationPreparation @8, LiteDbConnectionProfileRepository* @16, ↳ CredentialMigrationDocument @225, ↳ RetiredCredentialReferenceDocument @237 |
| LiteDbConnectionProfileRepository.EnvironmentVault.cs | 39 | LiteDbConnectionProfileRepository* @6 |
| LiteDbConnectionProfileRepository.ImportCheckpoint.cs | 127 | LiteDbConnectionProfileRepository* @9 |
| LiteDbConnectionProfileRepository.ProfileCredentialWrite.cs | 228 | CredentialRecoverySnapshot @8, LiteDbConnectionProfileRepository* @16, ↳ ProfileCredentialWriteDocument @206, ↳ ProfileCredentialCleanupDocument @214, ↳ RetiredProfileCredentialDocument @222 |
| LiteDbConnectionProfileRepository.ProfilerCapture.cs | 83 | LiteDbConnectionProfileRepository* @8 |
| LiteDbConnectionProfileRepository.QueryHistory.cs | 99 | LiteDbConnectionProfileRepository* @6, ↳ QueryHistoryDocument @65 |
| LiteDbConnectionProfileRepository.SavedQueries.cs | 95 | LiteDbConnectionProfileRepository* @6, ↳ SavedQueryDocument @57 |
| LiteDbConnectionProfileRepository.SchemaLearning.cs | 696 | LearnedSchemaAvailability @7, LearnedSchemaReadResult @26, LiteDbConnectionProfileRepository* @46, ↳ MutableFieldStatistics @619 |
| LiteDbConnectionProfileRepository.SchemaLearningAvailability.cs | 28 | LiteDbConnectionProfileRepository* @13 |
| LiteDbConnectionProfileRepository.ScriptHistory.cs | 66 | LiteDbConnectionProfileRepository* @6, ↳ ScriptHistoryDocument @54 |
| LiteDbConnectionProfileRepository.SecretScan.cs | 49 | LiteDbConnectionProfileRepository* @5 |
| LiteDbConnectionProfileRepository.WorkspaceSession.cs | 46 | LiteDbConnectionProfileRepository* @6 |
| LiteDbConnectionProfileRepository.cs | 108 | LiteDbConnectionProfileRepository* @14 |
| LiteDbDates.cs | 17 | LiteDbDates @4 |
| LocalAgentBoundedFileReader.cs | 42 | LocalAgentBoundedFileReader @5 |
| LocalAgentMcpConsole.cs | 13 | LocalAgentMcpConsole @6 |
| LocalAgentMcpServerExecutableLocator.cs | 17 | LocalAgentMcpServerExecutableLocator @7 |
| LocalAgentWorkspaceDirectoryProbe.cs | 9 | LocalAgentWorkspaceDirectoryProbe @5 |
| LocalAgentWorkspaceFileCatalog.cs | 46 | LocalAgentWorkspaceFileCatalog @5 |
| LocalAgentWorkspaceFileCreator.cs | 56 | LocalAgentWorkspaceFileCreator @6 |
| LocalAgentWorkspacePathProbe.cs | 59 | LocalAgentWorkspacePathProbe @5 |
| LocalAppUpdateStorage.cs | 134 | LocalAppUpdateStorage @11, ↳ Staging @65 |
| LocalDiagnosticLogDirectoryResolver.cs | 21 | LocalDiagnosticLogDirectoryResolver @6 |
| LocalDirectoryLauncher.cs | 20 | LocalDirectoryLauncher @7 |
| LocalExternalUriLauncher.cs | 21 | LocalExternalUriLauncher @7 |
| LocalFileMutationGate.cs | 8 | LocalFileMutationGate @4 |
| LocalHostEnvironmentSnapshot.cs | 12 | LocalHostEnvironmentSnapshot @6 |
| LocalHostPlatformSnapshot.cs | 11 | LocalHostPlatformSnapshot @6 |
| LocalModelDirectoryService.cs | 11 | LocalModelDirectoryService @5 |
| LocalModelFileAccess.cs | 26 | LocalModelFileAccess @6 |
| LocalMongoDatabaseExportFileAccess.cs | 213 | LocalMongoDatabaseExportFileAccess @8 |
| LocalProcessMemorySnapshot.cs | 22 | LocalProcessMemorySnapshot @7 |
| LocalResultPageExportService.cs | 24 | LocalResultPageExportService @6 |
| LocalScriptFileService.cs | 150 | LocalScriptFileService @7 |
| LocalTextExportFileService.cs | 32 | LocalTextExportFileService @6 |
| LocalWorkspaceFileService.cs | 150 | LocalWorkspaceFileService @6 |
| LocalWorkspacePathResolver.cs | 36 | LocalWorkspacePathResolver @6 |
| McpProxySystemAdapters.cs | 28 | McpProxySystemAdapterSet @7, McpProxySystemAdapters @12 |
| MongoProfileCredentialUri.cs | 172 | MongoProfileCredentialUri @6 |
| PendingAppUpdate.cs | 4 | PendingAppUpdate @3 |
| Processes/CodexAppServerHome.cs | 170 | CodexAppServerHome @9 |
| Processes/CodexAppServerProcess.cs | 223 | CodexAppServerProcess @12 |
| Processes/LocalCodexAppServerProcessLauncher.cs | 34 | LocalCodexAppServerProcessLauncher @6 |
| Processes/ProcessTreeNativeMethods.cs | 118 | ProcessTreeNativeMethods @10, ↳ SafeJobHandle @77, ↳ JobObjectBasicLimitInformation @82, ↳ IoCounters @96, ↳ JobObjectExtendedLimitInformation @107 |
| RemoteModelStorage.cs | 38 | RemoteModelStorage @6 |
| SecretServiceCryptography.cs | 108 | SecretServiceCryptography @13 |
| SecretServiceDbusWire.cs | 280 | SecretServiceDbusWire @7, ↳ WriteBody @186, SecretServicePrompt @248 |
| SecretServiceProtocol.cs | 47 | ISecretServiceWire @7, SecretServiceSearch @22, SecretServiceSession @23, SecretServiceUnlock @24, SecretServiceCreated @25, SecretServicePromptResult @26, SecretServiceSecret @29, SecretServiceException @43 |
| SecretServiceSessionAddress.cs | 158 | SecretServiceSessionAddress @12 |
| UnavailableClientTransportCredentialStore.cs | 16 | UnavailableClientTransportCredentialStore @7 |
| UnavailableSecretStore.cs | 37 | UnavailableSecretStore @7 |
| WindowsClientTransportCredentialStore.cs | 61 | WindowsClientTransportCredentialStore @11 |
| WindowsCredentialSecretStore.cs | 394 | WindowsCredentialSecretStore @10, IWindowsCredentialManagerNative @238, WindowsCredentialManagerNative @245, ↳ NativeCredential @362 |
