# Declarações em Core

[Inventário](inventario-classes.md) · [Core](../../../src/EsilvaSoft.KapibaraStudio.Core/EsilvaSoft.KapibaraStudio.Core.csproj) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md)

Linhas Roslyn por arquivo na revisão inicial. O prefixo ↳ indica aninhamento, o asterisco indica modificador partial. A posição após @ é a linha da declaração. Um traço indica ausência de tipos na configuração analisada.

| Caminho relativo ao projeto | Linhas | Declarações |
| --- | --- | --- |
| ActivityRefreshBudget.cs | 34 | ActivityRefreshBudget @4 |
| AgentAuditEvent.cs | 232 | AgentAuditEvent @4, AgentAuditChannel @219, AgentAuditDecision @220, AgentAuditOutcome @221, AgentAuditNamespaceKind @222, AgentAuditDecisionReason @223, AgentAuditApprovalState @231 |
| AgentAuthorizationPolicySnapshot.cs | 61 | AgentAuthorizationPolicySnapshot @6 |
| AgentInvocationContext.cs | 23 | AgentInvocationContext @4 |
| AgentInvocationScope.cs | 36 | AgentInvocationScope @4 |
| AgentInvocationScopeKind.cs | 8 | AgentInvocationScopeKind @3 |
| AgentNamespaceScope.cs | 53 | AgentNamespaceScope @4 |
| AgentOutputDataScope.cs | 11 | AgentOutputDataScope @4 |
| AgentOutputDestination.cs | 35 | AgentOutputDestination @7 |
| AgentOutputDestinationKind.cs | 18 | AgentOutputDestinationKind @7 |
| AgentPanelPreferences.cs | 55 | AgentPanelPreferences @11, AgentReasoningPreference @54 |
| AgentPermission.cs | 22 | AgentPermission @5 |
| AgentPermissionDecision.cs | 19 | AgentPermissionDecision @4 |
| AgentPermissionDenialReason.cs | 30 | AgentPermissionDenialReason @3 |
| AgentPermissionGrant.cs | 39 | AgentPermissionGrant @4 |
| AgentPermissionRequest.cs | 41 | AgentPermissionRequest @4 |
| AgentPermissionRiskCompatibility.cs | 17 | AgentPermissionRiskCompatibility @4 |
| AgentPrincipal.cs | 34 | AgentPrincipal @8 |
| AgentPrincipalOrigin.cs | 8 | AgentPrincipalOrigin @3 |
| AgentSchemaSamplingConsentGrant.cs | 117 | AgentSchemaSamplingConsentGrant @16 |
| AgentSchemaSamplingConsentSnapshot.cs | 57 | AgentSchemaSamplingConsentSnapshot @12 |
| AgentToolDescriptor.cs | 30 | AgentToolDescriptor @6 |
| AgentToolRisk.cs | 11 | AgentToolRisk @4 |
| Agents/AgentApprovalDecision.cs | 15 | AgentApprovalOutcome @3, AgentApprovalDecision @10 |
| Agents/AgentApprovalDetails.cs | 20 | AgentApprovalDetails @10 |
| Agents/AgentAttachment.cs | 49 | AgentAttachmentKind @4, AgentAttachmentDescriptor @25, AgentContextAttachment @36 |
| Agents/AgentAuthenticationMethod.cs | 29 | AgentAuthenticationMethod @7 |
| Agents/AgentCapabilityEvidence.cs | 15 | AgentCapabilityEvidence @4 |
| Agents/AgentContextSnapshot.cs | 32 | AgentContextCaptureRequest @7, AgentContextSnapshot @20 |
| Agents/AgentConversation.cs | 99 | AgentConversationEntryKind @4, AgentConversationEntry @26, AgentConversation @54, AgentConversationSummaryState @80, AgentConversationSummary @92 |
| Agents/AgentDataDestinationKind.cs | 12 | AgentDataDestinationKind @7 |
| Agents/AgentEditProposal.cs | 78 | AgentEditHunkState @4, AgentEditHunk @31, AgentEditProposal @54 |
| Agents/AgentEvent.cs | 92 | AgentEventKind @3, AgentTurnOutcome @30, AgentEvent @44 |
| Agents/AgentIdentifiers.cs | 20 | AgentSessionId @3, AgentTurnId @12 |
| Agents/AgentInteractionIds.cs | 27 | AgentToolCallId @3, AgentApprovalId @10, AgentMessageId @21 |
| Agents/AgentOperationMode.cs | 22 | AgentOperationMode @8 |
| Agents/AgentProviderAuthState.cs | 21 | AgentProviderAuthState @4 |
| Agents/AgentProviderCapabilities.cs | 114 | AgentProviderCapabilities @9 |
| Agents/AgentProviderDescriptor.cs | 63 | AgentProviderDescriptor @8 |
| Agents/AgentProviderEvent.cs | 35 | LocalToolCallRejection @4, AgentProviderEvent @18 |
| Agents/AgentProviderPermissions.cs | 168 | AgentDataSendingPermissions @4, AgentWorkspacePermissions @29, AgentEditProposalPermissions @50, AgentAutomaticContextPermissions @58, AgentConnectionScope @66, AgentProviderPermissions @77 |
| Agents/AgentProviderSessionUpdate.cs | 30 | AgentProviderSessionChange @4, AgentProviderSessionUpdate @25 |
| Agents/AgentProviderStatus.cs | 62 | AgentProviderStatus @7 |
| Agents/AgentQueryExecutionSnapshot.cs | 53 | AgentQueryExecutionSnapshot @6, AgentQueryOrigin @37, AgentQueryResultSnapshot @39 |
| Agents/AgentReasoningOptions.cs | 5 | AgentReasoningOptions @4 |
| Agents/AgentSessionOptions.cs | 55 | AgentSessionOptions @9, LocalAgentExchange @54 |
| Agents/AgentToolOrigin.cs | 17 | AgentToolOrigin @6 |
| Agents/AgentToolResult.cs | 22 | AgentToolResultStatus @3, AgentToolResult @13 |
| Agents/AgentTurnCancellationReport.cs | 19 | AgentTurnCancellationReport @8 |
| Agents/AgentTurnPlan.cs | 98 | AgentProposalHandling @4, AgentConfirmationCategories @19, AgentTurnBlockReason @52, AgentTurnPlan @72 |
| Agents/AgentTurnRequest.cs | 56 | AgentTurnRequest @11 |
| Agents/AgentUsageMetrics.cs | 25 | AgentUsageScope @3, AgentUsageMetrics @7 |
| Agents/AgentWorkspaceContext.cs | 30 | AgentWorkspaceContext @10 |
| Agents/AgentWriteApproval.cs | 39 | AgentWriteOperationKind @4, AgentWriteApprovalVerdict @17, AgentWriteApprovalPrompt @32 |
| AggregationQuery.cs | 34 | AggregationQuery @3 |
| AiAccelerationMode.cs | 4 | AiAccelerationMode @3 |
| AiExecutionProvider.cs | 4 | AiExecutionProvider @3 |
| AiHardwareProfileJson.cs | 10 | AiHardwareProfileSettings @4 |
| AiHardwareTier.cs | 73 | AiHardwareTier @3, AiHardwareProfile @14, AiHardwareTiers @22 |
| AppReleaseAsset.cs | 4 | AppReleaseAsset @3 |
| AppReleaseCandidate.cs | 4 | AppReleaseCandidate @3 |
| AppUpdateRelease.cs | 5 | AppUpdateRelease @4 |
| AppUpdateSelector.cs | 69 | AppUpdateSelector @3 |
| AppVersion.cs | 94 | AppVersion @7 |
| ApplicationLanguage.cs | 41 | ApplicationLanguage @6, ApplicationLanguages @14 |
| AuditEntry.cs | 43 | AuditEntry @4 |
| AutocompleteMode.cs | 4 | AutocompleteMode @3 |
| AutocompleteSettings.cs | 213 | AutocompleteSettings @5 |
| AutocompleteTokenBudget.cs | 35 | AutocompleteTokenBudget @6 |
| BsonDatePresentation.cs | 38 | BsonDatePresentation @7 |
| BulkInsertRequest.cs | 31 | BulkInsertRequest @4 |
| CollectionCountRequest.cs | 50 | CollectionCountRequest @5 |
| CollectionCountResult.cs | 4 | CollectionCountResult @3 |
| CollectionCreateRequest.cs | 154 | CollectionCreateRequest @6 |
| CollectionDropRequest.cs | 26 | CollectionDropRequest @4 |
| CollectionMaintenancePreflight.cs | 124 | CollectionMaintenancePreflight @8 |
| CollectionRenameRequest.cs | 46 | CollectionRenameRequest @4 |
| CollectionValidationAction.cs | 8 | CollectionValidationAction @3 |
| CollectionValidationInfo.cs | 8 | CollectionValidationInfo @4 |
| CollectionValidationLevel.cs | 9 | CollectionValidationLevel @3 |
| CollectionValidationRequest.cs | 56 | CollectionValidationRequest @6 |
| ConnectionProfile.cs | 147 | ConnectionProfile @5 |
| ConnectionProfileDraft.cs | 71 | ConnectionProfileDraft @6 |
| ConnectionTestResult.cs | 8 | ConnectionTestResult @3 |
| ConsoleExecutionResult.cs | 11 | ConsoleExecutionResult @3 |
| ConsoleHistoryEntry.cs | 14 | ConsoleHistoryEntry @3 |
| ConsoleOperation.cs | 4 | ConsoleOperation @3 |
| ConsoleRequest.cs | 5 | ConsoleRequest @3 |
| ConsoleResultSet.cs | 14 | ConsoleResultSet @3 |
| ConsoleScripts.cs | 21 | ConsoleScripts @5 |
| ConsoleStatement.cs | 4 | ConsoleStatement @3 |
| ConsoleWriteConfirmation.cs | 7 | ConsoleWriteConfirmation @3 |
| CurrentActivitySnapshot.cs | 147 | CurrentActivityEntry @8, CurrentActivitySnapshot @21 |
| DatabaseCreateRequest.cs | 38 | DatabaseCreateRequest @4 |
| DatabaseDefinitionImportPreview.cs | 20 | DatabaseDefinitionPlannedStatus @3, DatabaseDefinitionImportPreviewItem @11, DatabaseDefinitionImportPreview @19 |
| DatabaseDefinitionManifest.cs | 224 | DatabaseDefinitionManifest @9, CollectionDefinitionSnapshot @97, IndexDefinitionSnapshot @156, ViewDefinitionSnapshot @179, CollectionValidationInfoValidation @213 |
| DatabaseDefinitionRestoreException.cs | 21 | DatabaseDefinitionRestoreException @4 |
| DatabaseDefinitionRestoreReport.cs | 148 | DatabaseDefinitionKind @3, DatabaseDefinitionRestoreStatus @11, DatabaseDefinitionCollision @19, DatabaseDefinitionRestoreItem @31, DatabaseDefinitionRestoreReport @86 |
| DatabaseDropRequest.cs | 33 | DatabaseDropRequest @4 |
| DatabaseExportRequest.cs | 33 | DatabaseExportRequest @4, DatabaseExportStage @24, DatabaseExportProgress @31 |
| DatabaseExportResult.cs | 9 | DatabaseExportResult @4 |
| DatabaseImportPreview.cs | 32 | DatabaseImportObjectKind @3, DatabaseImportPreviewItem @6, DatabaseImportPreview @16 |
| DatabaseImportPreviewStaleException.cs | 9 | DatabaseImportPreviewStaleException @4 |
| DatabaseImportProgress.cs | 28 | DatabaseImportStage @4, DatabaseImportProgress @16 |
| DatabaseImportRequest.cs | 44 | DatabaseImportDuplicatePolicy @4, DatabaseImportRequest @6 |
| DatabaseImportResult.cs | 12 | DatabaseImportResult @4 |
| DewExecution.cs | 11 | DewExecution @4 |
| DistinctValuesRequest.cs | 56 | DistinctValuesRequest @5 |
| DistinctValuesResult.cs | 4 | DistinctValuesResult @3 |
| DocumentDuplicateDraft.cs | 35 | DocumentDuplicateDraft @9 |
| DocumentMutationResult.cs | 4 | DocumentMutationResult @3 |
| DocumentUpdateRequest.cs | 75 | DocumentUpdateRequest @6 |
| DynamicValues.cs | 44 | DynamicValues @7 |
| EditorCommandDispatcher.cs | 37 | EditorCommandDispatcher @10 |
| EditorCommandIds.cs | 65 | EditorCommandIds @8 |
| EditorCommandScope.cs | 18 | EditorCommandScope @7 |
| EditorKey.cs | 11 | EditorKey @4 |
| EditorKeyBindings.cs | 80 | EditorKeyBindings @10 |
| EditorKeyEvent.cs | 12 | EditorKeyEvent @7 |
| EditorKeyGesture.cs | 102 | EditorKeyGesture @12 |
| EditorKeyModifiers.cs | 5 | EditorKeyModifiers @3 |
| EnvironmentDefinition.cs | 4 | EnvironmentDefinition @3 |
| EnvironmentSnapshot.cs | 13 | EnvironmentSnapshot @6 |
| EnvironmentVault.cs | 26 | EnvironmentVault @3 |
| ExplorerScriptOperation.cs | 4 | ExplorerScriptOperation @3 |
| ExplorerScripts.cs | 37 | ExplorerScripts @5 |
| ExtendedJsonComparer.cs | 76 | ExtendedJsonComparer @6 |
| ExtendedJsonConstructorRewriter.cs | 222 | ExtendedJsonConstructorRewriter @11 |
| ExtendedJsonDescription.cs | 5 | ExtendedJsonDescription @4 |
| ExtendedJsonFormatter.cs | 129 | ExtendedJsonFormatter @11 |
| ExtendedJsonShape.cs | 4 | ExtendedJsonShape @3 |
| ExtendedJsonValue.cs | 124 | ExtendedJsonValue @7 |
| FindAndModifyResult.cs | 5 | FindAndModifyResult @4 |
| GeneratedIdentifier.cs | 4 | GeneratedIdentifier @3 |
| IdentifierDisplayOptions.cs | 8 | IdentifierDisplayOptions @4 |
| IdentifierKind.cs | 4 | IdentifierKind @3 |
| IdentifierRepresentationMode.cs | 11 | IdentifierRepresentationMode @9 |
| IdentifierRepresentationService.cs | 245 | IdentifierRepresentationService @11 |
| IdentifierValue.cs | 9 | IdentifierValue @8 |
| ImportCheckpoint.cs | 96 | ImportCheckpointKind @6, ImportCheckpointState @7, ImportCheckpoint @10, ImportRestartDecision @52, ImportCheckpointRecovery @55 |
| IndexBuildProgressParser.cs | 87 | IndexBuildProgressParser @6, IndexBuildProgress @80 |
| IndexCreateRequest.cs | 266 | IndexCreateRequest @6 |
| IndexDropRequest.cs | 30 | IndexDropRequest @3 |
| IndexInfo.cs | 4 | IndexInfo @3 |
| IndexRedundancyAnalyzer.cs | 117 | IndexRedundancyAnalyzer @6, ↳ KeyPart @112, ↳ ParsedIndex @113, IndexRedundancyFinding @116 |
| IndexVisibilityRequest.cs | 25 | IndexVisibilityRequest @3 |
| InstanceInfo.cs | 4 | InstanceInfo @3 |
| LegacyCredentialInventory.cs | 22 | LegacyCredentialCategory @4, LegacyCredentialFinding @12, LegacyCredentialInventory @15 |
| LinuxPackageManager.cs | 5 | LinuxPackageManager @4 |
| LinuxPackageUpdateGuidance.cs | 64 | LinuxPackageUpdateGuidance @8 |
| LocalModelRole.cs | 5 | LocalModelRole @4 |
| MongoQuery.cs | 70 | MongoQuery @3 |
| MqlSuggestion.cs | 4 | MqlSuggestion @3 |
| MqlSuggestionKind.cs | 11 | MqlSuggestionKind @3 |
| PrefixCacheMode.cs | 5 | PrefixCacheMode @4 |
| ProfilerCaptureTicket.cs | 36 | ProfilerCaptureState @3, ProfilerCaptureTicket @6 |
| ProfilerCaptureTopology.cs | 26 | ProfilerCaptureTopology @7 |
| ProfilerConfigurationRequest.cs | 153 | ProfilerFilterMode @8, ProfilerSettings @10, ProfilerConfigurationRequest @77, ProfilerConfigurationResult @148 |
| Properties/AssemblyInfo.cs | 10 | — |
| QueryDiagnosticException.cs | 8 | QueryDiagnosticException @4 |
| QueryHistoryEntry.cs | 62 | QueryHistoryEntry @3 |
| QueryPage.cs | 7 | QueryPage @3 |
| QueryResultExportSerializer.cs | 86 | QueryResultExportSerializer @5 |
| ResultCompleteness.cs | 5 | ResultCompleteness @4 |
| ResultOrigin.cs | 13 | ResultOrigin @4 |
| SavedQuery.cs | 51 | SavedQuery @4 |
| ScriptHistoryEntry.cs | 63 | ScriptHistoryEntry @5 |
| SecretReference.cs | 22 | SecretReference @4 |
| StandaloneImportRequest.cs | 39 | StandaloneImportRequest @4, StandaloneImportResult @35, TransferPreviewField @37, TransferDocumentPreview @38 |
| StructuredResultDocument.cs | 45 | StructuredResultDocument @6 |
| StructuredResultSet.cs | 54 | StructuredResultSet @6 |
| TopologyInfo.cs | 4 | TopologyInfo @3 |
| TransferImportSchema.cs | 48 | TransferImportFormat @4, TransferFieldType @7, TransferColumnMapping @9, TransferImportSchema @16 |
| UuidCodec.cs | 152 | UuidCodec @10 |
| UuidDisplayKind.cs | 4 | UuidDisplayKind @3 |
| UuidDisplayPolicy.cs | 30 | UuidDisplayPolicy @9 |
| UuidDisplayText.cs | 4 | UuidDisplayText @3 |
| UuidDisplayValue.cs | 4 | UuidDisplayValue @3 |
| UuidRepresentation.cs | 8 | UuidRepresentation @6 |
| ViewDependencyChain.cs | 63 | ViewDependencyChain @4, ViewNamespaceDefinition @53, ViewDependencyResolution @55 |
| ViewMaterializationRequest.cs | 55 | ViewMaterializationRequest @6, ViewMaterializationResult @52 |
| ViewUpdateRequest.cs | 60 | ViewUpdateRequest @6 |
| WindowPreferences.cs | 34 | WindowPreferences @8, ResultViewPreference @27 |
| WorkspaceDraft.cs | 35 | WorkspaceDraft @3 |
| WorkspacePreferences.cs | 99 | WorkspacePreferences @5 |
| WorkspaceSession.cs | 12 | WorkspaceSession @3 |
