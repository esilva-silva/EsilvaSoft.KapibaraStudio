# Publicação de arquivos e processos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-07-004](../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md) · [OC-11-002](../tasks/fase-11/OC-11-002-revisar-arquivos-e-processos.md)

Aplicar o [contrato de arquivos](../../MVP/contratos/arquivos-agentes.md). Vincular opt-in e confirmação ao destino e conteúdo exatos, conferir limites antes da publicação e usar criação exclusiva. Se outro processo ocupar o destino, conservar o arquivo existente.

Para exportações, separar temporário por operação e limpar apenas itens próprios. Para processos externos preservar localização oficial, argumentos delimitados, cancelamento e encerramento observável. Não reintroduzir mongosh. Validar comportamento em Windows e Linux.

**Referências na revisão inicial** — [MongoDatabaseExportImportService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) · [MongoDatabaseExportDefinitionsTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportDefinitionsTests.cs) · [IAgentWorkspaceFileCreator](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentWorkspaceFileCreator.cs) · [AgentWorkspaceFileCreationIntegrationTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/AgentWorkspaceFileCreationIntegrationTests.cs).
