# Declarações em Desktop

[Inventário](inventario-classes.md) · [Desktop](../../../src/EsilvaSoft.KapibaraStudio.Desktop/EsilvaSoft.KapibaraStudio.Desktop.csproj) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md)

Linhas Roslyn por arquivo na revisão inicial. O prefixo ↳ indica aninhamento, o asterisco indica modificador partial. A posição após @ é a linha da declaração. Um traço indica ausência de tipos na configuração analisada.

| Caminho relativo ao projeto | Linhas | Declarações |
| --- | --- | --- |
| AgentApprovalWindow.axaml.cs | 81 | AgentApprovalWindow* @13 |
| AgentChatPanel.axaml.cs | 536 | AgentChatPanel* @19, ↳ HistoryScrollState @435 |
| AgentCliSignOutWindow.axaml.cs | 39 | AgentCliSignOutWindow* @12 |
| AgentEditProposalReviewWindow.axaml.cs | 19 | AgentEditProposalReviewWindow* @7 |
| AgentPermissionsWindow.axaml.cs | 23 | AgentPermissionsWindow* @8 |
| Agents/AgentChatPorts.cs | 223 | AgentProviderPresentation @34, IAgentProviderCatalog @88, AgentChatServicesFactory @112, AgentChatServices @180 |
| Agents/AgentCliAccountPorts.cs | 108 | AgentCliProviderProfile @8, AgentCliReadScopeRejection @22, AgentCliProtectedArea @43, AgentCliProtectedRelation @60, AgentCliReadScope @76, IAgentCliAccountPresentation @101 |
| Agents/AgentEditProposalApplier.cs | 245 | IAgentBufferEditor @12, AgentHunkTextEdit @36, AgentEditApplyOutcome @39, AgentEditProposalApplier @47 |
| Agents/AgentEditProposalStore.cs | 308 | AgentEditProposalStatus @11, AgentEditProposalEntry @33, AgentEditProposalMutation @70, AgentEditProposalStore @84, ↳ Detacher @297 |
| Agents/AgentProviderAvailabilityService.cs | 361 | AgentProviderAvailabilityState @7, AgentProviderAvailability @25, AgentProviderAvailabilityService @43 |
| Agents/AgentUiDispatch.cs | 59 | AgentUiDispatch @10 |
| Agents/DesktopAgentAccountManager.cs | 93 | IAgentCliAccountPresentationHandler @7, DesktopAgentAccountManager @18 |
| Agents/DesktopAgentApiKeyStore.cs | 155 | DesktopAgentApiKeyStore @20 |
| Agents/DesktopAgentProviderCatalog.cs | 136 | DesktopAgentProviderCatalog @21 |
| Agents/DesktopAgentToolConfirmationPrompt.cs | 57 | DesktopAgentToolConfirmationPrompt @12, ↳ Detacher @44 |
| Agents/DesktopAgentWorkspaceContextSource.cs | 51 | DesktopAgentWorkspaceContextSource @13, ↳ Detacher @40 |
| Agents/IAgentChatHost.cs | 37 | AgentConnectionChoice @6, IAgentChatHost @13 |
| AiCompletionFallbackMessages.cs | 76 | AiCompletionFallbackMessages @17 |
| AiCompletionPreviewPresenter.cs | 125 | AiCompletionPreviewState @4, AiCompletionPreviewPresenter @39 |
| App.AgentAccountOperations.cs | 155 | App* @9 |
| App.ClaudeCodeAccountHandler.cs | 120 | App* @7, ↳ ClaudeCodeAccountHandler @10 |
| App.CodexAccountHandler.cs | 34 | App* @8, ↳ CodexAccountHandler @11 |
| App.CopilotAccountHandler.cs | 36 | App* @7, ↳ CopilotAccountHandler @10 |
| App.axaml.cs | 231 | App* @24 |
| Branding.cs | 7 | Branding @3 |
| CompletionWindowPresenter.cs | 66 | CompletionWindowPresenter @9 |
| ConnectionsWindow.axaml.cs | 55 | ConnectionsWindow* @9 |
| DesktopOperationErrorMessages.cs | 11 | DesktopOperationErrorMessages @6 |
| DialogAccessKeys.cs | 58 | DialogAccessKeys @11 |
| Dialogs.cs | 96 | Dialogs @18 |
| DocumentJsonWindow.axaml.cs | 38 | DocumentJsonWindow* @9 |
| DocumentMutationWindow.axaml.cs | 31 | DocumentMutationWindow* @8 |
| EnvironmentsWindow.axaml.cs | 17 | EnvironmentsWindow* @7 |
| HistoryWindow.axaml.cs | 48 | HistoryWindow* @8 |
| IdentifierModePanel.axaml.cs | 25 | IdentifierModePanel* @6 |
| InlineCompletionTextBlock.cs | 48 | InlineCompletionTextBlock @10 |
| KeyboardLayoutSymbol.cs | 68 | KeyboardLayoutSymbol @13 |
| Language/Text/AvaloniaTextSnapshot.cs | 101 | AvaloniaTextSnapshot @12, ↳ DocumentState @70 |
| LocalizationExtension.cs | 40 | LocExtension @12, ↳ LocalizationValueConverter @31 |
| MainWindow.AgentPanel.cs | 234 | MainWindow* @17, ↳ AgentPanelPlacement @83 |
| MainWindow.Explorer.cs | 115 | MainWindow* @12 |
| MainWindow.Preferences.cs | 31 | MainWindow* @6 |
| MainWindow.WindowLayout.cs | 97 | MainWindow* @12 |
| MainWindow.axaml.cs | 437 | MainWindow* @16 |
| MarkdownNoticeRenderer.cs | 222 | MarkdownNoticeRenderer* @12 |
| Preferences/AppearancePage.axaml.cs | 9 | AppearancePage* @5 |
| Preferences/AutocompletePage.axaml.cs | 9 | AutocompletePage* @5 |
| Preferences/GeneralPage.axaml.cs | 9 | GeneralPage* @5 |
| Preferences/HardwarePage.axaml.cs | 26 | HardwarePage* @7 |
| Preferences/IdentifiersPage.axaml.cs | 9 | IdentifiersPage* @5 |
| Preferences/KapiIcon.cs | 49 | KapiIcon @10 |
| Preferences/LocalAgentPage.axaml.cs | 9 | LocalAgentPage* @5 |
| Preferences/ModelsPage.axaml.cs | 42 | ModelsPage* @8 |
| Preferences/PreferenceIconConverter.cs | 26 | PreferenceIconConverter @8 |
| Preferences/PreferenceRow.cs | 43 | PreferenceRow @8 |
| Preferences/ProvidersPage.axaml.cs | 85 | ProvidersPage* @14 |
| PreferencesWindow.axaml.cs | 193 | PreferencesWindow* @11 |
| Program.cs | 37 | Program @6 |
| SyntaxHighlighting/ImePreeditLayer.cs | 63 | ImePreeditLayer @9 |
| SyntaxHighlighting/LongLineElementGenerator.cs | 71 | LongLineElementGenerator @12, ↳ ElidedText @53 |
| SyntaxHighlighting/MongoTextEditor.cs | 317 | MongoTextEditor @21, ↳ TrackingTextInputMethodClient @192, ↳ MongoColorizer @285 |
| SyntaxHighlighting/MongoTextEditorAutomationPeer.cs | 41 | MongoTextEditorAutomationPeer @8 |
| SyntaxHighlighting/SyntaxSettings.cs | 14 | SyntaxSettings @7 |
| SyntaxHighlighting/SyntaxStyles.cs | 62 | SyntaxStyles @10 |
| SyntaxHighlighting/SyntaxTextBlock.cs | 25 | SyntaxTextBlock @9 |
| ThirdPartyLicensesWindow.axaml.cs | 51 | ThirdPartyLicensesWindow* @8 |
| UuidRepresentationPanel.axaml.cs | 9 | UuidRepresentationPanel* @5 |
| ViewModels/AgentApprovalViewModel.cs | 302 | AgentApprovalPhase @11, AgentApprovalViewModel* @29 |
| ViewModels/AgentChatConversation.cs | 277 | AgentChatConversation* @14 |
| ViewModels/AgentChatItems.cs | 631 | AgentChatItemViewModel @14, AgentChatRole @22, AgentChatMessageItem* @28, AgentReasoningItem* @97, AgentToolCallState @149, AgentToolCallItem* @160, AgentApprovalCardState @314, AgentApprovalCardItem* @324, AgentToolConfirmationState @350, AgentToolConfirmationCardItem* @365, AgentEditProposalCardItem* @489, AgentChatNoticeItem @613 |
| ViewModels/AgentChatMessageBlock.cs | 44 | AgentChatMessageBlock* @7 |
| ViewModels/AgentChatViewModel.Confirmations.cs | 140 | AgentChatViewModel* @7 |
| ViewModels/AgentChatViewModel.Context.cs | 370 | AgentChatViewModel* @9, AgentWorkspaceFilePickerViewModel* @257, AgentWorkspaceFileChoice @364 |
| ViewModels/AgentChatViewModel.Conversations.cs | 951 | AgentChatViewModel* @12, ↳ Unsubscriber @77 |
| ViewModels/AgentChatViewModel.LocalModels.cs | 180 | AgentChatViewModel* @7, ↳ PackageChoice @11 |
| ViewModels/AgentChatViewModel.Metrics.cs | 168 | AgentChatViewModel* @8, AgentMetricText @122 |
| ViewModels/AgentChatViewModel.Permissions.cs | 450 | AgentSendBlock @10, AgentChatViewModel* @30, ↳ PermissionsSlot @35 |
| ViewModels/AgentChatViewModel.Turn.cs | 653 | AgentChatViewModel* @8, ↳ TurnRun @11 |
| ViewModels/AgentChatViewModel.cs | 1029 | AgentChatState @13, AgentChatViewModel* @50 |
| ViewModels/AgentCliReadScopeText.cs | 55 | AgentCliReadScopeText @10 |
| ViewModels/AgentContextChipViewModel.cs | 88 | AgentContextChipViewModel* @14 |
| ViewModels/AgentEditProposalReviewViewModel.cs | 133 | AgentEditProposalReviewViewModel* @10, AgentEditProposalHunkViewModel @121 |
| ViewModels/AgentModeOption.cs | 158 | AgentModeOption* @11, AgentHistoryItemKind @53, AgentHistoryItemViewModel* @64 |
| ViewModels/AgentPermissionsViewModel.cs | 369 | AgentPermissionsViewModel* @12, AgentConnectionPermissionItem* @332, AgentProductToolPermissionItem* @351 |
| ViewModels/AgentProfileOption.cs | 16 | AgentProfileOption* @7 |
| ViewModels/AgentProviderOption.cs | 130 | AgentProviderOption @7 |
| ViewModels/AgentSettingsViewModel.cs | 855 | AgentCliSignOutPrompt @11, AgentSettingsViewModel* @24 |
| ViewModels/AppUpdateUiState.cs | 5 | AppUpdateUiState @4 |
| ViewModels/AppUpdateViewModel.cs | 144 | AppUpdateViewModel* @9 |
| ViewModels/ApplicationStatusViewModel.cs | 106 | ApplicationStatusViewModel* @7 |
| ViewModels/AutocompleteSettingsViewModel.AgentProfiles.cs | 106 | DewDeviceOption @9, AutocompleteSettingsViewModel* @14 |
| ViewModels/AutocompleteSettingsViewModel.Budgets.cs | 287 | AutocompleteSettingsViewModel* @10 |
| ViewModels/AutocompleteSettingsViewModel.Downloads.cs | 221 | AutocompleteSettingsViewModel* @11 |
| ViewModels/AutocompleteSettingsViewModel.Roles.cs | 40 | AutocompleteSettingsViewModel* @6 |
| ViewModels/AutocompleteSettingsViewModel.cs | 488 | AutocompleteSettingsViewModel* @10 |
| ViewModels/CollectionRenameTargetPreview.cs | 23 | CollectionRenameTargetPreview @5 |
| ViewModels/CollectionValidationReadback.cs | 41 | CollectionValidationReadback @6 |
| ViewModels/ConnectionChoice.cs | 11 | ConnectionChoice @5 |
| ViewModels/ConnectionsViewModel.cs | 59 | ConnectionsViewModel* @8 |
| ViewModels/DocumentJsonViewModel.cs | 24 | DocumentJsonViewModel* @7 |
| ViewModels/DocumentMutationViewModel.cs | 94 | DocumentMutationViewModel* @18 |
| ViewModels/DocumentSnapshotFilter.cs | 100 | DocumentSnapshotFilter @6 |
| ViewModels/DocumentWriteConflict.cs | 4 | DocumentWriteConflict @3 |
| ViewModels/EnvironmentsViewModel.cs | 100 | EnvironmentsViewModel* @9 |
| ViewModels/ExplorerDetailsViewModel.cs | 83 | ExplorerDetailsViewModel* @8 |
| ViewModels/ExplorerNodeKind.cs | 4 | ExplorerNodeKind @3 |
| ViewModels/ExplorerNodeViewModel.cs | 125 | ExplorerNodeViewModel* @9 |
| ViewModels/HardwareOption.cs | 13 | HardwareOption* @6 |
| ViewModels/IdentifierModeChoice.cs | 6 | IdentifierModeChoice @5 |
| ViewModels/IdentifierPreferenceViewModel.cs | 126 | IdentifierPreferenceViewModel* @8 |
| ViewModels/IdentifierPreviewRow.cs | 4 | IdentifierPreviewRow @3 |
| ViewModels/LocalModelOption.cs | 51 | LocalModelOption* @9 |
| ViewModels/LocalizationViewModel.AgentAccounts.cs | 234 | LocalizationViewModel* @3 |
| ViewModels/LocalizationViewModel.Agents.cs | 524 | LocalizationViewModel* @3 |
| ViewModels/LocalizationViewModel.cs | 1957 | LocalizationViewModel* @10 |
| ViewModels/LocalizedConsoleItems.cs | 49 | LocalizedConsoleHistoryItem @7, LocalizedConsoleResultItem @38 |
| ViewModels/MainWindowViewModel.Audit.cs | 68 | MainWindowViewModel* @10 |
| ViewModels/MainWindowViewModel.CollectionAdmin.cs | 397 | MainWindowViewModel* @10 |
| ViewModels/MainWindowViewModel.CollectionMaintenance.cs | 301 | MainWindowViewModel* @8, ↳ CollectionMaintenanceKind @289, ↳ CollectionMaintenancePlan @290, ↳ CollectionMaintenanceState @298, ↳ CollectionMaintenanceTopology @299 |
| ViewModels/MainWindowViewModel.CollectionPreview.cs | 129 | MainWindowViewModel* @8 |
| ViewModels/MainWindowViewModel.DatabaseAdmin.cs | 522 | MainWindowViewModel* @12, ↳ ImportPreviewSnapshot @58 |
| ViewModels/MainWindowViewModel.Documents.cs | 190 | MainWindowViewModel* @10 |
| ViewModels/MainWindowViewModel.Identifiers.cs | 73 | MainWindowViewModel* @10 |
| ViewModels/MainWindowViewModel.ImportRecovery.cs | 234 | MainWindowViewModel* @10, ↳ ImportCheckpointChoice @12, ↳ ImportRecoveryVerification @19 |
| ViewModels/MainWindowViewModel.Indexes.cs | 512 | MainWindowViewModel* @11 |
| ViewModels/MainWindowViewModel.MetricHistory.cs | 50 | MainWindowViewModel* @7 |
| ViewModels/MainWindowViewModel.ProfilerCapture.cs | 114 | MainWindowViewModel* @9, ↳ ProfilerCaptureChoice @12 |
| ViewModels/MainWindowViewModel.Profiles.cs | 351 | MainWindowViewModel* @10 |
| ViewModels/MainWindowViewModel.Query.cs | 240 | MainWindowViewModel* @9 |
| ViewModels/MainWindowViewModel.QueryHistory.cs | 192 | MainWindowViewModel* @8 |
| ViewModels/MainWindowViewModel.SchemaAutocomplete.cs | 87 | MainWindowViewModel* @9 |
| ViewModels/MainWindowViewModel.ServerAdmin.cs | 149 | MainWindowViewModel* @11 |
| ViewModels/MainWindowViewModel.StandaloneImport.cs | 191 | MainWindowViewModel* @9, ↳ StandalonePreviewSnapshot @29 |
| ViewModels/MainWindowViewModel.ViewMaterialization.cs | 253 | MainWindowViewModel* @8, ↳ ViewMaterializationPreview @10 |
| ViewModels/MainWindowViewModel.cs | 375 | MainWindowViewModel* @10 |
| ViewModels/PreferencesViewModel.cs | 221 | PreferencesSection @7, PreferenceLink* @9, PreferencesViewModel* @19, ↳ Page @21 |
| ViewModels/RemoteModelOption.cs | 46 | RemoteModelOption @8 |
| ViewModels/ResultDocumentViewModel.cs | 80 | ResultDocumentViewModel @7 |
| ViewModels/ResultEditAvailability.cs | 5 | ResultEditAvailability @4 |
| ViewModels/ResultFieldViewModel.cs | 65 | ResultFieldViewModel @7 |
| ViewModels/ResultNodeKind.cs | 4 | ResultNodeKind @3 |
| ViewModels/ResultNodeViewModel.cs | 189 | ResultNodeViewModel* @10 |
| ViewModels/ResultTextSegment.cs | 5 | ResultTextSegment @4 |
| ViewModels/ResultTreeState.cs | 10 | ResultTreeState @4 |
| ViewModels/ResultViewMode.cs | 4 | ResultViewMode @3 |
| ViewModels/TraditionalCompletionResult.cs | 13 | TraditionalCompletionResult @11 |
| ViewModels/UuidPreferenceViewModel.cs | 90 | UuidPreferenceViewModel* @8 |
| ViewModels/UuidPreviewRow.cs | 9 | UuidPreviewRow @5 |
| ViewModels/UuidRepresentationChoice.cs | 6 | UuidRepresentationChoice @5 |
| ViewModels/WorkspaceCompletionProfileResolver.cs | 16 | WorkspaceCompletionProfileResolver @10 |
| ViewModels/WorkspaceFileNodeViewModel.cs | 58 | WorkspaceFileNodeViewModel* @7 |
| ViewModels/WorkspaceTabViewModel.AgentChat.cs | 71 | WorkspaceTabViewModel* @9 |
| ViewModels/WorkspaceTabViewModel.AiCompletion.cs | 99 | WorkspaceTabViewModel* @5 |
| ViewModels/WorkspaceTabViewModel.Autocomplete.cs | 133 | WorkspaceTabViewModel* @10 |
| ViewModels/WorkspaceTabViewModel.Console.cs | 35 | WorkspaceTabViewModel* @7 |
| ViewModels/WorkspaceTabViewModel.History.cs | 94 | WorkspaceTabViewModel* @9 |
| ViewModels/WorkspaceTabViewModel.Results.cs | 422 | WorkspaceTabViewModel* @10, ↳ ResultPresentation @265 |
| ViewModels/WorkspaceTabViewModel.TraditionalCompletion.cs | 189 | WorkspaceTabViewModel* @10 |
| ViewModels/WorkspaceTabViewModel.cs | 374 | WorkspaceTabViewModel* @8 |
| ViewModels/WorkspaceThemeOption.cs | 14 | WorkspaceThemeOption @5 |
| ViewModels/WorkspaceViewModel.Agents.cs | 222 | WorkspaceViewModel* @14 |
| ViewModels/WorkspaceViewModel.CredentialRecovery.cs | 55 | WorkspaceViewModel* @11 |
| ViewModels/WorkspaceViewModel.Explorer.cs | 349 | WorkspaceViewModel* @11 |
| ViewModels/WorkspaceViewModel.Layout.cs | 72 | WorkspaceViewModel* @9 |
| ViewModels/WorkspaceViewModel.ModelProvisioning.cs | 37 | WorkspaceViewModel* @6 |
| ViewModels/WorkspaceViewModel.Tabs.cs | 166 | WorkspaceViewModel* @9 |
| ViewModels/WorkspaceViewModel.UuidPreferences.cs | 58 | WorkspaceViewModel* @6 |
| ViewModels/WorkspaceViewModel.WorkspaceFiles.cs | 212 | WorkspaceViewModel* @6 |
| ViewModels/WorkspaceViewModel.cs | 340 | WorkspaceViewModel* @12 |
| WorkspaceTabView.Autocomplete.Ai.cs | 296 | WorkspaceTabView* @26 |
| WorkspaceTabView.Autocomplete.Snippets.cs | 78 | WorkspaceTabView* @7, ↳ SnippetSession @43 |
| WorkspaceTabView.Autocomplete.Traditional.cs | 333 | WorkspaceTabView* @18 |
| WorkspaceTabView.Autocomplete.cs | 532 | WorkspaceTabView* @24 |
| WorkspaceTabView.Documents.cs | 35 | WorkspaceTabView* @8 |
| WorkspaceTabView.Results.cs | 231 | WorkspaceTabView* @15 |
| WorkspaceTabView.axaml.cs | 351 | WorkspaceTabView* @17, ↳ AgentBufferEditor @68 |
| WorkspaceToolsWindow.axaml.cs | 91 | WorkspaceToolsWindow* @10 |
