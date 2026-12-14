# Declarações em Application

[Inventário](inventario-classes.md) · [Application](../../../src/EsilvaSoft.KapibaraStudio.Application/EsilvaSoft.KapibaraStudio.Application.csproj) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md)

Linhas Roslyn por arquivo na revisão inicial. O prefixo ↳ indica aninhamento, o asterisco indica modificador partial. A posição após @ é a linha da declaração. Um traço indica ausência de tipos na configuração analisada.

| Caminho relativo ao projeto | Linhas | Declarações |
| --- | --- | --- |
| AdministrationMetricHistory.cs | 148 | AdministrationMetricSource @6, AdministrationMetric @17, AdministrationMetricSample @19, AdministrationMetricHistory @32 |
| AdministrationReadException.cs | 17 | AdministrationReadFailure @3, AdministrationReadException @9 |
| Agents/AgentAccountStatus.cs | 70 | AgentAccountInstallState @4, AgentAccountAuthState @19, AgentAccountStatus @41, AgentAccountCommandOutcome @55, AgentAccountCommandResult @69 |
| Agents/AgentActiveFileAttachmentAttestation.cs | 37 | AgentActiveFileAttachmentAttestation @6 |
| Agents/AgentApiKeyStore.cs | 170 | AgentApiKeyStore @12 |
| Agents/AgentAttachmentResolver.cs | 461 | AgentAttachmentRequest @11, AgentAttachmentError @18, AgentAttachmentFailure @48, AgentAttachmentResolution @52, AgentAttachmentResolver @73, ↳ Outcome @153 |
| Agents/AgentContextMeasurement.cs | 20 | AgentContextMeasurement @7, AgentContextMeasuredItem @19 |
| Agents/AgentContextProvider.cs | 209 | AgentContextProvider* @20 |
| Agents/AgentCredentialSetupOutcome.cs | 21 | AgentCredentialSetupOutcome @4 |
| Agents/AgentMcpSessionScopes.cs | 161 | AgentMcpSessionScope @12, IAgentMcpSessionScopes @48, AgentMcpSessionRegistry @68 |
| Agents/AgentModePolicy.cs | 208 | AgentPlatformFacts @9, AgentModePolicy @31 |
| Agents/AgentNativeChatTurnScopes.cs | 51 | AgentNativeChatTurnScope @7, IAgentNativeChatTurnScopes @23, AgentNativeChatTurnScopeRegistry @32 |
| Agents/AgentPermissionEvaluator.cs | 110 | AgentPermissionEvaluator @6 |
| Agents/AgentPersistenceResult.cs | 49 | AgentPersistenceStatus @4, AgentPersistenceOutcome @26, AgentPersistenceResult @34, AgentPersistenceResult @40 |
| Agents/AgentPolicyConcurrencyException.cs | 11 | AgentPolicyConcurrencyException @4 |
| Agents/AgentProductToolNames.cs | 82 | AgentProductToolNames @10 |
| Agents/AgentProviderCatalog.cs | 125 | AgentProviderCatalog @11 |
| Agents/AgentProviderEntry.cs | 7 | AgentProviderEntry @6 |
| Agents/AgentProviderIds.cs | 9 | AgentProviderIds @4 |
| Agents/AgentRedactionMarkers.cs | 61 | AgentRedactionMarkers @10 |
| Agents/AgentRuntime.Interactions.cs | 905 | AgentRuntime* @7 |
| Agents/AgentRuntime.State.cs | 389 | AgentRuntime* @6, ↳ TurnCancelReason @9, ↳ InteractionState @22, ↳ SessionState @32, ↳ MessageState @84, ↳ ToolCallState @91, ↳ ObservedToolState @111, ↳ ApprovalState @120, ↳ WriteApprovalPhase @150, ↳ WriteCallState @165, ↳ TurnState @234, ↳ Failure @241 |
| Agents/AgentRuntime.Turn.cs | 704 | AgentRuntime* @6 |
| Agents/AgentRuntime.cs | 443 | AgentRuntime* @14 |
| Agents/AgentRuntimeEventQueue.cs | 217 | AgentEventEnqueueResult @6, AgentRuntimeEventQueue @19, ↳ Entry @210 |
| Agents/AgentRuntimeException.cs | 13 | AgentRuntimeException @3 |
| Agents/AgentRuntimeOptions.cs | 85 | AgentRuntimeOptions @7 |
| Agents/AgentRuntimeWriteApprovalBridge.cs | 42 | AgentRuntimeWriteApprovalBridge @20 |
| Agents/AgentSchemaSamplingConsentConcurrencyException.cs | 11 | AgentSchemaSamplingConsentConcurrencyException @4 |
| Agents/AgentSecretRedaction.cs | 14 | AgentSecretRedaction @8 |
| Agents/AgentSessionToolPorts.cs | 38 | AgentSessionToolPorts @12 |
| Agents/AgentSystemPromptBuilder.cs | 159 | AgentSystemPromptContext @10, AgentSystemPromptBuilder @28 |
| Agents/AgentToolDescriptions.cs | 25 | AgentToolDescriptions @4 |
| Agents/AgentToolExposure.cs | 109 | AgentToolExposureStage @7, AgentWriteToolRelease @31, AgentToolExposure @46 |
| Agents/AgentToolInvocationQuota.cs | 142 | AgentToolInvocationQuota @4, ↳ TurnUsage @96, ↳ Lease @98 |
| Agents/AgentToolInvocationResult.cs | 54 | AgentToolInvocationResult @7 |
| Agents/AgentToolLiteralEjson.Write.cs | 155 | AgentToolLiteralEjson* @11 |
| Agents/AgentToolLiteralEjson.cs | 660 | AgentToolLiteralEjson* @15 |
| Agents/AgentToolOutputScopes.cs | 28 | AgentToolOutputScopes @11 |
| Agents/AgentToolRegistry.Approve.cs | 543 | AgentToolRegistry* @25, ↳ ConfirmationTicket @541 |
| Agents/AgentToolRegistry.CachedSchema.cs | 256 | AgentToolRegistry* @17, ↳ CachedFieldBuilder @174, ↳ CachedSchemaResponse @232, ↳ CachedSchemaField @246, ↳ CachedSchemaType @252 |
| Agents/AgentToolRegistry.CreateWorkspaceFile.cs | 133 | AgentToolRegistry* @8 |
| Agents/AgentToolRegistry.Indexes.cs | 213 | AgentToolRegistry* @9, ↳ IndexesResponse @207 |
| Agents/AgentToolRegistry.LegacyNames.cs | 12 | AgentToolRegistry* @3 |
| Agents/AgentToolRegistry.ProposeFileEdit.cs | 461 | AgentToolRegistry* @21, ↳ ProposalErrors @27, ↳ ProposalReceipt @454 |
| Agents/AgentToolRegistry.QuerySnapshot.cs | 199 | AgentToolRegistry* @8 |
| Agents/AgentToolRegistry.Release.cs | 168 | AgentToolRegistry* @6 |
| Agents/AgentToolRegistry.SessionTools.cs | 268 | AgentToolRegistry* @14, ↳ WorkspaceContextResponse @250, ↳ WorkspaceActiveFile @255, ↳ WorkspaceTab @261 |
| Agents/AgentToolRegistry.cs | 1272 | AgentToolRegistry* @13, ↳ NamesResponse @1067, ↳ PolicyLoadResult @1178, ↳ ListConnectionsResponse @1261, ↳ ConnectionSummary @1265, ↳ AuthorizedConnectionSnapshot @1270 |
| Agents/AgentUsageAccumulator.cs | 67 | AgentUsageAccumulator @7 |
| Agents/AgentWorkspaceExclusions.cs | 176 | AgentWorkspaceExclusions @21 |
| Agents/AgentWorkspacePaths.cs | 245 | AgentWorkspacePathError @4, AgentWorkspacePaths @40 |
| Agents/AgentWriteApprovalCoordinator.cs | 238 | AgentWriteApprovalCoordinator @14, ↳ EntryState @227, ↳ Entry @229 |
| Agents/AgentWriteApprovalInteractionAuthority.cs | 50 | AgentWriteApprovalInteractionAuthority @15 |
| Agents/AgentWriteProposal.cs | 166 | AgentWriteProposal @18 |
| Agents/Broker/AgentBrokerEndpoint.cs | 61 | AgentBrokerEndpoint @11, AgentBrokerEndpointIdentity @59 |
| Agents/Broker/AgentBrokerFrameCodec.cs | 79 | AgentBrokerFrameCodec @11 |
| Agents/Broker/AgentBrokerMessage.cs | 38 | AgentBrokerMessage @12 |
| Agents/Broker/AgentBrokerProtocol.cs | 74 | AgentBrokerProtocol @8, ↳ MessageTypes @43, ↳ ErrorCodes @58 |
| Agents/Broker/AgentBrokerProtocolException.cs | 19 | AgentBrokerProtocolException @4 |
| Agents/Broker/AgentBrokerToolDescriptor.cs | 20 | AgentBrokerToolDescriptor @10 |
| Agents/Broker/IAgentBrokerLocalTransport.cs | 20 | IAgentBrokerLocalTransport @4, IAgentBrokerServerInstance @15 |
| Agents/Broker/IAgentMcpConsole.cs | 24 | IAgentMcpConsole @4, AgentMcpConsoleSession @13 |
| Agents/Broker/IClientTransportCredentialStore.cs | 12 | IClientTransportCredentialStore @7 |
| Agents/Editing/LineDiff.cs | 550 | LineDiffHunkStatus @7, LineDiffTextEdit @21, LineDiffHunkResult @34, LineDiff @53, ↳ LineTable @172, ↳ Region @363, ↳ Op @471 |
| Agents/FailClosedAgentInteractionAuthority.cs | 26 | FailClosedAgentInteractionAuthority @10 |
| Agents/FailClosedAgentSchemaSamplingConsentProvider.cs | 12 | FailClosedAgentSchemaSamplingConsentProvider @7 |
| Agents/IAgentAccountHandler.cs | 15 | IAgentAccountHandler @7 |
| Agents/IAgentAccountManager.cs | 42 | AgentAccountCheckPolicy @8, IAgentAccountManager @24 |
| Agents/IAgentApiKeyStore.cs | 23 | IAgentApiKeyStore @11 |
| Agents/IAgentApprovalDetailsSource.cs | 17 | IAgentApprovalDetailsSource @12 |
| Agents/IAgentAuditRepository.cs | 15 | IAgentAuditRepository @6 |
| Agents/IAgentAuthorizationPolicyProvider.cs | 10 | IAgentAuthorizationPolicyProvider @6 |
| Agents/IAgentAuthorizationPolicyRepository.cs | 20 | IAgentAuthorizationPolicyRepository @6 |
| Agents/IAgentBoundedFileReader.cs | 12 | AgentFileReadState @3, AgentFileReadResult @4, IAgentBoundedFileReader @7 |
| Agents/IAgentContextProvider.cs | 14 | IAgentContextProvider @10 |
| Agents/IAgentConversationRepository.cs | 46 | IAgentConversationRepository @14 |
| Agents/IAgentEditProposalSink.cs | 40 | AgentEditProposalSubmissionStatus @6, AgentEditProposalSubmission @21, IAgentEditProposalSink @36 |
| Agents/IAgentInteractionAuthority.cs | 23 | IAgentInteractionAuthority @9 |
| Agents/IAgentMcpChannelProvisioner.cs | 91 | AgentMcpChannelStatus @6, McpServerLaunchSpec @39, AgentMcpChannelHandle @50, AgentMcpChannelProvisioning @52, IAgentMcpChannelProvisioner @66 |
| Agents/IAgentMcpServerExecutableLocator.cs | 8 | IAgentMcpServerExecutableLocator @4 |
| Agents/IAgentMongoCountSource.cs | 15 | IAgentMongoCountSource @6, AgentMongoCountQuery @12, AgentMongoCountResult @14 |
| Agents/IAgentMongoDistinctSource.cs | 19 | IAgentMongoDistinctSource @6, AgentMongoDistinctQuery @12, AgentMongoDistinctPage @15, AgentMongoDistinctTruncationReason @18 |
| Agents/IAgentMongoExplainSource.cs | 12 | IAgentMongoExplainSource @5, AgentMongoExplainResult @11 |
| Agents/IAgentMongoFindSource.cs | 23 | IAgentMongoFindSource @6, AgentMongoFindQuery @15, AgentMongoFindPage @18, AgentMongoFindByIdQuery @21 |
| Agents/IAgentMongoIndexSource.cs | 42 | IAgentMongoIndexSource @7, AgentMongoIndexSummary @17, AgentMongoIndexPage @33, AgentMongoSearchIndexSummary @37, AgentMongoSearchIndexPage @40 |
| Agents/IAgentMongoWriteSource.cs | 166 | IAgentMongoWriteSource @31, AgentMongoWriteApproval @60, AgentMongoWriteTargetKind @80, AgentMongoWriteTarget @87, AgentMongoWriteSnapshot @99, AgentMongoInsertRequest @103, AgentMongoUpdateRequest @110, AgentMongoDeleteRequest @120, AgentMongoCreateIndexRequest @130, AgentMongoDropIndexRequest @137, AgentMongoWriteStatus @144, AgentMongoWriteResult @164 |
| Agents/IAgentPermissionEvaluator.cs | 10 | IAgentPermissionEvaluator @6 |
| Agents/IAgentProvider.cs | 70 | IAgentProvider @5, IAgentSession @32 |
| Agents/IAgentProviderPermissionsRepository.cs | 20 | IAgentProviderPermissionsRepository @13 |
| Agents/IAgentProviderSessionCleanup.cs | 8 | IAgentProviderSessionCleanup @4 |
| Agents/IAgentRuntime.cs | 26 | IAgentRuntime @5 |
| Agents/IAgentSchemaSamplingConsentProvider.cs | 28 | IAgentSchemaSamplingConsentProvider @12, AgentSchemaSamplingRequest @17 |
| Agents/IAgentSchemaSamplingConsentRepository.cs | 32 | IAgentSchemaSamplingConsentRepository @11 |
| Agents/IAgentStdioProcess.cs | 16 | IAgentStdioProcess @8 |
| Agents/IAgentToolBindingProvider.cs | 26 | IAgentToolBindingProvider @11, AgentToolBinding @22 |
| Agents/IAgentToolConfirmationPrompt.cs | 43 | AgentToolConfirmationDecision @9, AgentToolConfirmationRequest @22, IAgentToolConfirmationPrompt @39 |
| Agents/IAgentToolRegistry.cs | 42 | IAgentToolRegistry @9 |
| Agents/IAgentWorkspaceContextSource.cs | 15 | IAgentWorkspaceContextSource @11 |
| Agents/IAgentWorkspaceDirectoryProbe.cs | 8 | IAgentWorkspaceDirectoryProbe @4 |
| Agents/IAgentWorkspaceFileCatalog.cs | 12 | AgentWorkspaceFileEntry @3, AgentWorkspaceFileListing @4, IAgentWorkspaceFileCatalog @7 |
| Agents/IAgentWorkspaceFileCreator.cs | 12 | AgentFileCreationStatus @3, IAgentWorkspaceFileCreator @6 |
| Agents/IAgentWorkspacePathProbe.cs | 11 | IAgentWorkspacePathProbe @4 |
| Agents/IAgentWriteApprovalAuthority.cs | 98 | IAgentWriteApprovalAuthority @11, AgentWriteApprovalConsumption @27, AgentWriteApprovalTicket @42, AgentWriteApprovalGrant @55, IAgentWriteApprovalPrompt @84, FailClosedAgentWriteApprovalPrompt @93 |
| Agents/IClaudeCodeSystem.cs | 51 | IClaudeCodeSystem @4, ClaudeCodeExecutableCandidate @25, ClaudeCodeExecutableFingerprint @26, ClaudeCodeProbeResult @27, ClaudeCodeAccountCommandState @29, IClaudeCodeProcess @40 |
| Agents/ICodexAppServerProcessLauncher.cs | 14 | ICodexAppServerProcessLauncher @4 |
| Agents/ICopilotAccountCommands.cs | 21 | CopilotCliAvailability @4, CopilotAccountCommandState @9, ICopilotAccountCommands @15 |
| Agents/ICopilotCliConfiguration.cs | 10 | ICopilotCliConfiguration @4 |
| Agents/InternalAgentToolBindingProvider.cs | 131 | InternalAgentToolBindingProvider @16 |
| Agents/LocalAgentAvailability.cs | 60 | LocalAgentUnavailableReason @6, LocalAgentCapabilities @28, LocalAgentAvailability @53 |
| Agents/LocalAgentProfileCoordinator.cs | 178 | LocalAgentProfilePlan @7, LocalAgentProfileCoordinator @27 |
| Agents/LocalAgentPromptBuilder.cs | 166 | LocalAgentToolDefinition @9, LocalAgentPromptInput @12, LocalAgentPromptBuilder @17 |
| Agents/LocalAgentProvider.cs | 875 | LocalAgentProvider @18, ↳ Session @209 |
| Agents/LocalAgentToolCallParser.cs | 155 | LocalAgentToolCallParser @7 |
| Agents/NativeChatTurnPolicyProvider.cs | 116 | NativeChatTurnPolicyProvider @11 |
| Agents/Qwen3ChatMlFallbackRenderer.cs | 115 | Qwen3ChatMlFallbackRenderer @8 |
| AggregationFieldInference.cs | 209 | AggregationFieldInference @7, ↳ Shape @154, ↳ ShapeParser @164 |
| AiAutocompleteProvider.cs | 93 | AiAutocompleteProvider @8, AutocompleteCapture @89 |
| AiCompletionProvider.cs | 75 | IAiCompletionProvider @13, AiCompletionProvider @40, AiCompletionProviderExtensions @57 |
| AiContext/AiContextContractResolver.cs | 58 | AiContextContractResolver @17, AiContextContractNotSupportedException @44 |
| AiContext/AiContextPipeline.cs | 412 | AiPromptFormatCost @21, AiPromptFailure @31, AiPromptResult @52, AiPromptRequest @132, AiContextPipeline @199, ↳ EditorText @292, ↳ CutState @389 |
| AiContext/EditorContextV1Contract.cs | 26 | EditorContextV1Contract @16 |
| AiContext/EditorContextV2Contract.cs | 28 | EditorContextV2Contract @18 |
| AiContext/Experimental/ExperimentalContextContract.cs | 130 | ExperimentalContextContract @47, ExperimentalContextContracts @119 |
| AiContext/Experimental/ExperimentalContextInput.cs | 71 | ExperimentalContextInput @20 |
| AiContext/Experimental/ExperimentalSnapshotProjection.cs | 113 | ExperimentalSnapshotProjection @34 |
| AiContext/Experimental/FewShotContextContract.cs | 94 | FewShotContextContract @27 |
| AiContext/Experimental/JsonContextContract.cs | 140 | JsonContextContract @27 |
| AiContext/Experimental/MinimalContextContract.cs | 59 | MinimalContextContract @28 |
| AiContext/Experimental/SectionsContextContract.cs | 77 | SectionsContextContract @23 |
| AiContext/IAiContextContract.cs | 28 | IAiContextContract @17 |
| AiContext/TokenRatioCalibration.cs | 106 | TokenRatioCalibrationReport @20, TokenRatioCalibration @54 |
| AiGenerationPipeline.cs | 562 | AiCompletionFailure @11, AiCompletionCandidate @53, AiCompletionUpdate @95, AiGenerationRequest @147, AiGenerationPipeline @202, ↳ ModelContext @558, ↳ PreparedRequest @560 |
| AiProviderUnavailableException.cs | 46 | AiProviderUnavailableException @7 |
| AppUpdateAvailability.cs | 9 | AppUpdateAvailability @8 |
| ApplicationOperation.cs | 10 | ApplicationOperation @3 |
| ApplicationOperationPriority.cs | 4 | ApplicationOperationPriority @3 |
| ApplicationOperationScope.cs | 73 | ApplicationOperationScope @3 |
| ApplicationOperationService.cs | 50 | ApplicationOperationService @4 |
| ApplicationOperationStatus.cs | 4 | ApplicationOperationStatus @3 |
| AuditJsonSerializer.cs | 24 | AuditJsonSerializer @6 |
| AutocompleteContextBuilder.cs | 107 | AutocompleteContextBuilder @8 |
| AutocompleteContextSnapshot.cs | 26 | AutocompleteContextSnapshot @3 |
| AutocompleteService.cs | 57 | AutocompleteService @8 |
| AutocompleteTargetField.cs | 51 | AutocompleteTargetField @12 |
| BasicAutocompleteProvider.cs | 36 | BasicAutocompleteProvider @7 |
| CodeValidationResult.cs | 4 | CodeValidationResult @3 |
| CompletionOutputProcessor.cs | 318 | CompletionOutputProcessor @21, InnerCloserContext @225, StructuralStopDetector @249 |
| CompletionSession.cs | 75 | CompletionSession @8 |
| DeepSeekFimPromptBuilder.cs | 30 | DeepSeekFimPromptBuilder @5 |
| ExplicitSortDirection.cs | 67 | ExplicitSortDirection* @8 |
| IAgentCredentialProvider.cs | 11 | IAgentCredentialProvider @7 |
| IAgentPrincipalAuthority.cs | 130 | AgentPrincipalIssueStatus @5, AgentPrincipalIssueResult @21, AgentChannelEnrollmentStatus @46, AgentChannelEnrollmentResult @59, AgentChannelRevocationStatus @66, IAgentPrincipalAuthority @83 |
| IAppUpdateService.cs | 25 | IAppUpdateService @5 |
| IAppUpdateStorage.cs | 28 | AppUpdateInstallation @9, IAppUpdateStorage @13, IAppUpdateStaging @23 |
| IApplicationOperationService.cs | 14 | IApplicationOperationService @3 |
| IAuditRepository.cs | 11 | IAuditRepository @5 |
| IAutocompleteDiagnostics.cs | 7 | IAutocompleteDiagnostics @3 |
| IAutocompleteService.cs | 50 | CompletionSourcePolicy @14, IAutocompleteService @23 |
| ICodeFormatter.cs | 7 | ICodeFormatter @3 |
| ICodeValidator.cs | 7 | ICodeValidator @3 |
| IConnectionProfileCredentialStatusProvider.cs | 11 | IConnectionProfileCredentialStatusProvider @4 |
| IConnectionProfileRepository.cs | 13 | IConnectionProfileRepository @5 |
| IConnectionSecretStore.cs | 10 | IConnectionSecretStore @4 |
| IConsoleDatabaseSession.cs | 10 | IConsoleDatabaseSession @6 |
| IConsoleDatabaseSessionFactory.cs | 12 | IConsoleDatabaseSessionFactory @5 |
| IConsoleHistoryRepository.cs | 10 | IConsoleHistoryRepository @5 |
| IConsoleRuntime.cs | 14 | IConsoleRuntime @5 |
| IDiagnosticLogDirectoryResolver.cs | 9 | IDiagnosticLogDirectoryResolver @4 |
| IEnvironmentVaultRepository.cs | 10 | IEnvironmentVaultRepository @5 |
| IExplorerMetadataService.cs | 13 | IExplorerMetadataService @5 |
| IExternalUriLauncher.cs | 11 | IExternalUriLauncher @4 |
| IHostEnvironmentSnapshot.cs | 8 | IHostEnvironmentSnapshot @4 |
| IHostPlatformSnapshot.cs | 9 | IHostPlatformSnapshot @4 |
| IImportCheckpointRepository.cs | 13 | IImportCheckpointRepository @5 |
| ILegacyConnectionCredentialMigration.cs | 36 | LegacyConnectionCredentialMigrationStatus @3, LegacyConnectionCredentialMigrationResult @16, LegacyConnectionCredentialRecoveryResult @21, ILegacyConnectionCredentialMigration @24 |
| ILegacyCredentialInventoryRepository.cs | 10 | ILegacyCredentialInventoryRepository @6 |
| ILocalDirectoryLauncher.cs | 12 | ILocalDirectoryLauncher @4 |
| ILocalWorkspacePaths.cs | 15 | ILocalWorkspacePaths @4 |
| IModelDirectoryService.cs | 9 | IModelDirectoryService @4 |
| IMongoDatabaseExportFileAccess.cs | 36 | IMongoDatabaseExportFileAccess @4, IStreamingMongoDatabaseExportFileAccess @17, IExportDirectoryCleanupAccess @24, IExportDirectoryCommitAccess @31 |
| IMongoWorkspaceService.cs | 114 | IMongoWorkspaceService @5 |
| IProcessMemorySnapshot.cs | 8 | IProcessMemorySnapshot @4 |
| IProfilerCaptureRepository.cs | 12 | IProfilerCaptureRepository @5 |
| IQueryHistoryRepository.cs | 11 | IQueryHistoryRepository @5 |
| IResultPageExportService.cs | 7 | IResultPageExportService @3 |
| ISavedQueryRepository.cs | 13 | ISavedQueryRepository @5 |
| IScriptFileService.cs | 9 | IScriptFileService @3 |
| IScriptHistoryRepository.cs | 11 | IScriptHistoryRepository @5 |
| ISecretStore.cs | 20 | ISecretStore @10 |
| ITextExportFileService.cs | 15 | ITextExportFileService @4, TextExportFileAlreadyExistsException @10 |
| ITextFileService.cs | 37 | TextFileEncoding @3, TextFileRevision @12, TextFileConflictException @17, TextFileDocument @22, ITextFileService @29 |
| IWorkspaceFileService.cs | 14 | WorkspaceFileEntry @3, IWorkspaceFileService @5 |
| IWorkspaceSessionRepository.cs | 10 | IWorkspaceSessionRepository @5 |
| IncrementalCompletion.cs | 39 | IncrementalCompletion @4 |
| InlineCompletionCoordinator.cs | 182 | InlineCompletionCancelReason @8, InlineCompletionCoordinator @27 |
| InlineCompletionEditorState.cs | 35 | InlineCompletionEditorState @7 |
| InlineCompletionPolicy.cs | 43 | InlineCompletionPolicy @11 |
| InlineCompletionSuggestion.cs | 58 | InlineCompletionSuggestion @15 |
| JsonSchemaInference.cs | 145 | JsonSchemaInference @7, ↳ SchemaNode @136 |
| LocalAiModelService.cs | 981 | LocalAiModelService @14, ↳ ModelKey @972, ↳ ActiveModel @974, ↳ InlineProgress @976 |
| LocalAiStatusFormatter.cs | 133 | LocalAiStatusFormatter @8 |
| LocalModelMemoryPressureMonitor.cs | 72 | LocalModelMemoryPressureMonitor @11 |
| LocalWorkspacePaths.cs | 30 | LocalWorkspacePaths @4 |
| MetadataCache.cs | 652 | MetadataCache @14, ↳ Entry @592, ↳ ConnectionState @605 |
| MongoCompletionTarget.cs | 75 | MongoCompletionTarget @7 |
| MqlAutocompleteService.cs | 16 | MqlAutocompleteService @5 |
| OperationErrorMessages.cs | 83 | OperationErrorMessages* @9 |
| PriorityGate.cs | 70 | PriorityGate @4, ↳ Waiter @63 |
| ProfilerCaptureCoordinator.cs | 65 | ProfilerCaptureCoordinator @6 |
| Properties/AssemblyInfo.cs | 7 | — |
| QwenFimPromptBuilder.cs | 23 | QwenFimPromptBuilder @5 |
| SchemaLearning/BackgroundSchemaAnalyzer.cs | 344 | BackgroundSchemaAnalyzer @15, ↳ BatchState @307, ↳ DocumentState @313, ↳ FieldAccumulator @321 |
| SchemaLearning/ILearnedSchemaRepository.cs | 75 | LearnedSchemaHydrationState @4, LearnedSchemaHydrationResult @23, ILearnedSchemaRepository @30 |
| SchemaLearning/LearnedFieldPath.cs | 108 | LearnedFieldPath @12 |
| SchemaLearning/LearnedFieldStatistics.cs | 82 | LearnedFieldStatistics @9 |
| SchemaLearning/LearnedSchemaCatalogSource.cs | 276 | ILearnedSchemaOptOut @12, LearnedSchemaCatalogSource @57, ↳ HydrationState @264, ↳ NamespaceEntry @266 |
| SchemaLearning/LearnedSchemaKey.cs | 108 | LearnedSchemaKey @11 |
| SchemaLearning/LearnedSchemaSnapshot.cs | 80 | LearnedSchemaSnapshot @10 |
| SchemaLearning/LearnedSchemaTrust.cs | 71 | LearnedSchemaOrigin @4, LearnedSchemaSessionState @14, LearnedSchemaTrust @36 |
| SchemaLearning/SchemaCommitOutcome.cs | 17 | SchemaCommitOutcome @4 |
| SchemaLearning/SchemaCommitResult.cs | 12 | SchemaCommitResult @7 |
| SchemaLearning/SchemaFieldObservationDelta.cs | 77 | SchemaFieldObservationDelta @10 |
| SchemaLearning/SchemaLearningAdmission.cs | 25 | SchemaLearningAdmission @4 |
| SchemaLearning/SchemaLearningAdmissionPolicy.cs | 49 | SchemaLearningAdmissionPolicy @11 |
| SchemaLearning/SchemaLearningBatchContext.cs | 29 | SchemaLearningBatchContext @17 |
| SchemaLearning/SchemaLearningCoordinator.cs | 185 | SchemaLearningCoordinator @19 |
| SchemaLearning/SchemaLearningEnvelope.cs | 87 | SchemaLearningEnvelope @15 |
| SchemaLearning/SchemaLearningPolicy.cs | 21 | SchemaLearningPolicy @10 |
| SchemaLearning/SchemaLearningRejectionReason.cs | 27 | SchemaLearningRejectionReason @4 |
| SchemaLearning/SchemaLearningService.cs | 61 | SchemaLearningService @18 |
| SchemaLearning/SchemaObservationDelta.cs | 63 | SchemaObservationDelta @10 |
| SecretStoreAvailability.cs | 13 | SecretStoreAvailability @4 |
| SecretStoreFailure.cs | 18 | SecretStoreFailure @4 |
| SecretStoreFailureCode.cs | 13 | SecretStoreFailureCode @4 |
| SecretStoreResult.cs | 48 | SecretStoreOperationResult @4, SecretStoreResult @18, SecretStoreResults @37 |
| SnapdragonModelProvisioner.cs | 95 | SnapdragonModelProvisioner @7, ↳ InlineProgress @90 |
| SnapdragonRuntimeAvailability.cs | 32 | SnapdragonRuntimeAvailability @7 |
| SplitMongoIdentifier.cs | 57 | SplitMongoIdentifier @6 |
| StagedAppUpdate.cs | 7 | StagedAppUpdate @6 |
| WorkspaceService.cs | 436 | WorkspaceService @8 |
| WorkspaceSessionPersistencePolicy.cs | 47 | WorkspaceSessionPersistencePolicy @6 |
