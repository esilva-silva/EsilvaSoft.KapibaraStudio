# Declarações em Infrastructure

[Inventário](inventario-classes.md) · [Infrastructure](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/EsilvaSoft.KapibaraStudio.Infrastructure.csproj) · [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md)

Linhas Roslyn por arquivo na revisão inicial. O prefixo ↳ indica aninhamento, o asterisco indica modificador partial. A posição após @ é a linha da declaração. Um traço indica ausência de tipos na configuração analisada.

| Caminho relativo ao projeto | Linhas | Declarações |
| --- | --- | --- |
| AgentBrokerAuthenticationLimiter.cs | 52 | AgentBrokerAuthenticationLimiter @8 |
| AgentBrokerCallAdmission.cs | 108 | AgentBrokerAdmission @4, AgentBrokerCallAdmission @23, ↳ ChannelBudget @101 |
| AgentBrokerConnection.cs | 519 | AgentBrokerConnection @18 |
| AgentBrokerHost.cs | 288 | AgentBrokerHost @20 |
| AgentBrokerOptions.cs | 85 | AgentBrokerOptions @16 |
| AgentBrokerOutputScopes.cs | 15 | AgentBrokerOutputScopes @11 |
| AgentCredentialProvider.cs | 16 | AgentCredentialProvider @7 |
| AgentMcpChannelProvisioner.cs | 422 | AgentMcpChannelProvisioner @22, ↳ OpenSession @420 |
| AgentPlatformOptions.cs | 88 | AgentPlatformOptions @11 |
| AgentRuntimeHost.cs | 74 | AgentRuntimeHost @14 |
| AggregationPipelineValidator.cs | 38 | AggregationPipelineValidator @6 |
| AppUpdateOptions.cs | 22 | AppUpdateOptions @8 |
| AssemblyInfo.cs | 5 | — |
| AutocompleteDiagnostics.cs | 12 | AutocompleteDiagnostics @7 |
| ConnectionRouting.cs | 35 | ConnectionRouting @6 |
| ConsoleBootstrap.cs | 154 | ConsoleBootstrap @4 |
| ConsoleDatabaseSession.cs | 186 | ConsoleDatabaseSession @10 |
| ConsoleDatabaseSessionFactory.cs | 14 | ConsoleDatabaseSessionFactory @6 |
| ConsoleRuntime.cs | 224 | ConsoleRuntime @14 |
| ExplorerMetadataService.cs | 106 | ExplorerMetadataService @8 |
| GitHubAppUpdateService.cs | 158 | GitHubAppUpdateService @13, ↳ GitHubRelease @155, ↳ GitHubAsset @156 |
| IMongoClientPool.cs | 13 | IMongoClientPool @6 |
| LearnedSchemaOptOut.cs | 69 | LearnedSchemaOptOut @28 |
| LegacyConnectionCredentialMigration.cs | 98 | LegacyConnectionCredentialMigration @7 |
| MongoAgentExplainSource.cs | 139 | MongoAgentExplainSource @10 |
| MongoAgentFindSource.cs | 304 | MongoAgentFindSource @13 |
| MongoAgentIndexSource.cs | 280 | MongoAgentIndexSource @10 |
| MongoAgentWriteSource.Precondition.cs | 140 | MongoAgentWriteSource* @15 |
| MongoAgentWriteSource.Validation.cs | 216 | MongoAgentWriteSource* @11 |
| MongoAgentWriteSource.cs | 430 | MongoAgentWriteSource* @16, ↳ WriteKind @248, ↳ Outcome @256 |
| MongoClientPool.cs | 42 | MongoClientPool @6 |
| MongoCodeFormatter.cs | 72 | MongoCodeFormatter @11 |
| MongoCodeValidator.cs | 67 | MongoCodeValidator @8 |
| MongoCollectionMaintenancePreflight.cs | 64 | MongoCollectionMaintenanceGuard @5 |
| MongoDatabaseAdministrator.cs | 340 | MongoDatabaseAdministrator @9 |
| MongoDatabaseDefinitionImportPreview.cs | 154 | MongoDatabaseDefinitionImportPreview @10, ↳ PreviewManifest @145, ↳ PreviewCollection @151, ↳ PreviewView @152 |
| MongoDatabaseExportImportService.cs | 1932 | MongoDatabaseExportImportService @16, ↳ IdFingerprint @1445, ↳ ExportCollection @1539, ↳ ExportView @1540, ↳ PreparedImport @1541, ↳ PreparedCollection @1543, ↳ TargetNamespace @1544, ↳ PreparedView @1546, ↳ PreparedCollectionDefinition @1547, ↳ PreparedIndexDefinition @1558, ↳ PreparedDefinitionRestore @1560, ↳ DefinitionRestoreTracker @1564, ↳ ExportManifest @1653, ↳ ExportMetadata @1665, ↳ ExportServerVersion @1676, ↳ ExportServerTopology @1678, ↳ ExportFeatureCompatibilityVersion @1680, ↳ ExportOmissions @1682, ↳ HashingWriteStream @1686, ↳ HashingReadStream @1710, ↳ ExtendedJsonArrayReader @1753 |
| MongoDocumentMutator.cs | 131 | MongoDocumentMutator @8 |
| MongoIndexManager.cs | 89 | MongoIndexManager @8 |
| MongoJson.cs | 14 | MongoJson @6 |
| MongoMetadataSource.cs | 292 | MongoMetadataSource @14 |
| MongoOperationContext.cs | 121 | MongoOperationContext @14 |
| MongoQueryExecutor.cs | 220 | MongoQueryExecutor @9 |
| MongoServerAdministrator.cs | 154 | MongoServerAdministrator @10 |
| MongoStandaloneDocumentImportService.cs | 376 | MongoStandaloneDocumentImportService @13, ↳ IdFingerprint @335, ↳ HashingReadStream @337 |
| MongoWorkspaceService.cs | 440 | MongoWorkspaceService @15 |
| OperationEnvironment.cs | 56 | OperationEnvironment @6 |
| QueryServerDiagnostics.cs | 26 | QueryServerDiagnostics @6 |
| SchemaLearningHost.cs | 54 | SchemaLearningHost @23 |
| ServiceCollectionExtensions.cs | 280 | ServiceCollectionExtensions @13 |
| SessionConnectionSecretStore.cs | 18 | SessionConnectionSecretStore @7 |
| TransferDocumentParser.cs | 395 | TransferRowException @10, TransferParsedRow @17, TransferDocumentParser @20, ↳ BoundedTextCursor @205 |
| ViewMaterializationPipelineValidator.cs | 30 | ViewMaterializationPipelineValidator @6 |
