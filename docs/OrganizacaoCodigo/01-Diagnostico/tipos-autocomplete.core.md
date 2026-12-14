# Declarações em Autocomplete.Core

[Inventário](inventario-classes.md) · [Autocomplete.Core](../../../src/EsilvaSoft.KapibaraStudio.Autocomplete.Core/EsilvaSoft.KapibaraStudio.Autocomplete.Core.csproj) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md)

Linhas Roslyn por arquivo na revisão inicial. O prefixo ↳ indica aninhamento, o asterisco indica modificador partial. A posição após @ é a linha da declaração. Um traço indica ausência de tipos na configuração analisada.

| Caminho relativo ao projeto | Linhas | Declarações |
| --- | --- | --- |
| AutocompleteMetrics.cs | 51 | AutocompleteMetrics @10 |
| AutocompleteRequest.cs | 22 | AutocompleteRequest @4 |
| AutocompleteResult.cs | 5 | AutocompleteResult @4 |
| BoundedMetadataResult.cs | 5 | BoundedMetadataResult @4 |
| CatalogCandidate.cs | 4 | CatalogCandidate @3 |
| CatalogCompleteness.cs | 5 | CatalogCompleteness @4 |
| CatalogMatch.cs | 4 | CatalogMatch @3 |
| CatalogQuery.cs | 33 | CatalogQuery @6 |
| CatalogResult.cs | 4 | CatalogResult @3 |
| CatalogScope.cs | 5 | CatalogScope @4 |
| CatalogSymbol.cs | 22 | CatalogSymbol @4 |
| CollectionDefinition.cs | 5 | CollectionDefinition @4 |
| CollectionEntry.cs | 4 | CollectionEntry @3 |
| CollectionKind.cs | 4 | CollectionKind @3 |
| CollectionMetadata.cs | 8 | CollectionMetadata @7 |
| CollectionSchema.cs | 49 | CollectionSchema @6 |
| Completion/CompletionContext.cs | 37 | CompletionContext @7 |
| Completion/CompletionDocumentation.cs | 5 | CompletionDocumentation @4 |
| Completion/CompletionDocumentationReference.cs | 11 | CompletionDocumentationReference @4 |
| Completion/CompletionDocumentationResolver.cs | 38 | CompletionDocumentationResolver @4 |
| Completion/CompletionEdit.cs | 6 | CompletionEdit @5 |
| Completion/CompletionItem.cs | 32 | CompletionItem @5 |
| Completion/CompletionItemKind.cs | 7 | CompletionItemKind @3 |
| Completion/CompletionItemTags.cs | 5 | CompletionItemTags @3 |
| Completion/CompletionList.cs | 9 | CompletionList @5 |
| Completion/CompletionProviderKind.cs | 4 | CompletionProviderKind @3 |
| Completion/CompletionRanker.cs | 320 | CompletionRanker @7, ↳ Candidate @269, ↳ UsageIdentity @290, ↳ UsageScope @310 |
| Completion/CompletionRequest.cs | 20 | CompletionRequest @4 |
| Completion/CompletionResponse.cs | 9 | CompletionResponse @3 |
| Completion/CompletionService.cs | 207 | CompletionService @6 |
| Completion/CompletionSource.cs | 4 | CompletionSource @3 |
| Completion/CompletionUsageTracker.cs | 120 | CompletionUsageTracker @9, ↳ Entry @49, CompletionUsageKey @98 |
| Completion/EditorRequestScope.cs | 66 | EditorRequestScope @4, ↳ RequestLease @57 |
| Completion/ICompletionProfileResolver.cs | 10 | ICompletionProfileResolver @5 |
| Completion/ICompletionProvider.cs | 8 | ICompletionProvider @3 |
| Completion/InlineCompletionConfidence.cs | 78 | InlineCompletionConfidence @9 |
| Completion/RankedCompletion.cs | 4 | RankedCompletion @3 |
| Completion/RankingProfile.cs | 20 | RankingProfile @4 |
| Completion/SnippetExpansion.cs | 4 | SnippetExpansion @3 |
| Completion/SnippetPlaceholder.cs | 7 | SnippetPlaceholder @6 |
| Completion/SnippetTemplate.cs | 233 | SnippetTemplate @11, ↳ Part @86, ↳ TextPart @87, ↳ TabStopPart @88, ↳ PlaceholderPart @89, ↳ ChoicePart @90, ↳ Parser @92 |
| Completion/TraditionalCompletionProvider.cs | 15 | TraditionalCompletionProvider @3 |
| Completion/TraditionalPreemptiveCompletionProvider.cs | 48 | TraditionalPreemptiveCompletionProvider @10 |
| CompletionPrivacy.cs | 24 | CompletionPrivacy @6 |
| ConcreteCollectionSchemaSampleResult.cs | 14 | ConcreteCollectionSchemaSampleResult @4, ConcreteCollectionSchemaSampleStatus @8 |
| ConnectionIdentity.cs | 24 | ConnectionIdentity @15 |
| Context/CompletionContextAnalysis.cs | 9 | CompletionContextAnalysis @7 |
| Context/CompletionContextCache.cs | 49 | CompletionContextCache @12, ↳ Entry @39, ↳ ContextKey @42 |
| Context/CompletionContextEngine.cs | 445 | CompletionContextEngine @12 |
| Context/CompletionCursorRole.cs | 10 | CompletionCursorRole @4 |
| Context/CompletionTrigger.cs | 5 | CompletionTrigger @4 |
| Context/ContextRequest.cs | 30 | ContextRequest @6 |
| Context/NamespaceChainReader.cs | 273 | NamespaceChainReader @11, ↳ Receiver @13, ↳ Reference @14, ↳ Statement @15 |
| Context/NamespaceTarget.cs | 12 | NamespaceTarget @4 |
| Context/NamespaceTargetConfidence.cs | 4 | NamespaceTargetConfidence @3 |
| Context/NamespaceTargetResolver.cs | 86 | NamespaceTargetResolver @10 |
| Context/PipelineField.cs | 12 | PipelineField @6 |
| Context/PipelineFieldState.cs | 9 | PipelineFieldState @4 |
| Context/PipelineInfo.cs | 245 | PipelineInfo @9 |
| Context/PipelineStage.cs | 24 | PipelineStage @7 |
| Context/PipelineStageProperty.cs | 17 | PipelineStageProperty @4 |
| Context/PipelineStageReader.cs | 350 | SiblingCollectionContext @5, PipelineStageReader @12 |
| Context/PipelineStageValue.cs | 43 | PipelineStageValue @4 |
| Context/PipelineValueKind.cs | 21 | PipelineValueKind @7 |
| Context/ShapeWalkResult.cs | 14 | ShapeWalkResult @4 |
| Context/ShapeWalker.cs | 206 | ShapeWalker @9 |
| EditorDialects.cs | 15 | EditorDialects @4 |
| EvidenceSources.cs | 18 | EvidenceSources @4 |
| Facts/AiBudget.cs | 37 | AiBudget @8 |
| Facts/AiFact.cs | 71 | AiFactScope @9, AiFact @50 |
| Facts/AiFactKind.cs | 56 | AiFactKind @8, AiFactOrigin @36, AiFactScopeKind @49 |
| Facts/AiFactPayload.cs | 93 | AiFactPayload @8 |
| Facts/AiFactSet.cs | 71 | AiFactSet @11 |
| Facts/EditorWindow.cs | 101 | EditorStatement @13, EditorWindow @51 |
| Facts/EditorWindowBuilder.cs | 154 | EditorWindowLimits @12, EditorWindowBuilder @65 |
| Facts/IRelevantContextSelector.cs | 68 | AiFactRequest @11, IAiFactSource @45, IRelevantContextSelector @64 |
| Facts/ITokenEstimator.cs | 13 | ITokenEstimator @8 |
| Facts/RelevantContextSelector.cs | 198 | RelevantContextSelector @24 |
| Facts/SimilarStatementFinder.cs | 130 | SimilarStatement @6, SimilarStatementFinder @33 |
| Facts/TokenRatioEstimator.cs | 31 | TokenRatioEstimator @8 |
| FieldNode.cs | 51 | FieldNode @6 |
| FieldTraits.cs | 5 | FieldTraits @3 |
| ICatalogSource.cs | 9 | ICatalogSource @3 |
| IKnowledgeCatalog.cs | 7 | IKnowledgeCatalog @3 |
| IMetadataCache.cs | 34 | IMetadataCache @5 |
| IMetadataInvalidationBus.cs | 8 | IMetadataInvalidationBus @3 |
| IMongoMetadataSource.cs | 31 | IMongoMetadataSource @6 |
| InvalidationStrength.cs | 4 | InvalidationStrength @3 |
| KnowledgeCatalog.cs | 115 | KnowledgeCatalog @23 |
| LanguageCatalogSource.cs | 67 | LanguageCatalogSource @4 |
| LanguageDefinition.cs | 186 | LanguageDefinition @7 |
| MetadataAccess.cs | 5 | MetadataAccess @4 |
| MetadataCacheOptions.cs | 24 | MetadataCacheOptions @3 |
| MetadataCatalogSource.cs | 194 | MetadataCatalogSource @8, ↳ SchemaMemo @190 |
| MetadataChange.cs | 4 | MetadataChange @3 |
| MetadataChangedEventArgs.cs | 13 | MetadataChangedEventArgs @7 |
| MetadataFreshness.cs | 4 | MetadataFreshness @3 |
| MetadataInvalidation.cs | 6 | MetadataInvalidation @4 |
| MetadataInvalidationBus.cs | 13 | MetadataInvalidationBus @3 |
| MetadataInvalidationEventArgs.cs | 7 | MetadataInvalidationEventArgs @3 |
| MetadataKey.cs | 8 | MetadataKey @3 |
| MetadataNamespace.cs | 4 | MetadataNamespace @3 |
| MetadataScope.cs | 4 | MetadataScope @3 |
| MetadataView.cs | 5 | MetadataView @4 |
| NameTable.cs | 137 | NameTable @10 |
| SampledDocument.cs | 4 | SampledDocument @3 |
| SampledElement.cs | 4 | SampledElement @3 |
| SampledField.cs | 5 | SampledField @4 |
| SchemaBuilder.cs | 375 | SchemaBuilder @7, ↳ Node @344 |
| SchemaSampleOptions.cs | 12 | SchemaSampleOptions @3 |
| ShapeDefinition.cs | 10 | ShapeDefinition @4 |
| ShapeKeyRule.cs | 13 | ShapeKeyRule @4 |
| SnippetSyntax.cs | 44 | SnippetSyntax @4 |
| SymbolKind.cs | 12 | SymbolKind @4 |
| SymbolKindExtensions.cs | 7 | SymbolKindExtensions @3 |
| SymbolKinds.cs | 16 | SymbolKinds @3 |
| SymbolTraits.cs | 5 | SymbolTraits @3 |
| Syntax/MongoLexer.cs | 232 | MongoTokenKind @6, MongoTokenTraits @12, MongoLexerMode @27, MongoToken @29, MongoLexerState @45, MongoLexer @57 |
| Syntax/MongoSyntaxTree.cs | 64 | MongoSyntaxNodeKind @5, MongoSyntaxDiagnosticKind @11, MongoSyntaxDiagnostic @16, MongoSyntaxNode @20, MongoSyntaxTree @45 |
| Syntax/SyntaxTreeCache.cs | 141 | SyntaxTreeParseKind @6, SyntaxTreeCacheResult @18, SyntaxTreeCache @39, ↳ Entry @129 |
| Syntax/TokenCache.cs | 139 | TokenCacheLexKind @6, DocumentTokens @23, TokenCache @38, ↳ Entry @128 |
| Syntax/TolerantParser.cs | 188 | TolerantParser @9 |
| SyntaxHighlighting/HighlightState.cs | 11 | HighlightState @9 |
| SyntaxHighlighting/ISyntaxHighlightingService.cs | 8 | ISyntaxHighlightingService @3 |
| SyntaxHighlighting/MongoSyntaxVocabulary.cs | 29 | MongoSyntaxVocabulary @10 |
| SyntaxHighlighting/SyntaxContext.cs | 7 | SyntaxContext @3 |
| SyntaxHighlighting/SyntaxHighlightClassifier.cs | 151 | SyntaxHighlightClassifier @6 |
| SyntaxHighlighting/SyntaxHighlightingOptions.cs | 14 | SyntaxHighlightingOptions @4 |
| SyntaxHighlighting/SyntaxHighlightingService.cs | 128 | SyntaxHighlightingService @10 |
| SyntaxHighlighting/SyntaxLanguage.cs | 4 | SyntaxLanguage @3 |
| SyntaxHighlighting/SyntaxLine.cs | 4 | SyntaxLine @3 |
| SyntaxHighlighting/SyntaxNamespace.cs | 4 | SyntaxNamespace @3 |
| SyntaxHighlighting/SyntaxSnapshot.cs | 9 | SyntaxSnapshot @3 |
| SyntaxHighlighting/SyntaxToken.cs | 4 | SyntaxToken @3 |
| SyntaxHighlighting/SyntaxTokenType.cs | 11 | SyntaxTokenType @3 |
| Text/ITextSnapshot.cs | 63 | ITextSnapshot @7, TextSnapshotVersion @37, TextChange @53 |
| Text/StringTextSnapshot.cs | 75 | StringTextSnapshot @8, ↳ History @73 |
| Text/TextSpan.cs | 34 | TextSpan @6 |
| UnavailableMetadataSource.cs | 20 | UnavailableMetadataSource @6 |
