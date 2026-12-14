# Métodos legíveis e coesos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-01-004](../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md) · [OC-07-004](../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md) · [OC-07-005](../tasks/fase-07/OC-07-005-separar-previa-de-importacao.md)

Em MongoDatabaseExportImportService separar inspeção sem escrita, exportação, confirmação e retomada. Manter na fachada a sequência e o cancelamento. Uma função deve permitir nomear o resultado e as falhas que comunica. Use retornos antecipados para pré-condições sem ocultar a limpeza.

Extrair código quando tiver entrada, saída e motivo de mudança próprios. Não fragmentar a ordem de commit e descarte em auxiliares de nomes vagos. Rever [limites](../07-Qualidade/metricas-e-limites.md) junto aos testes de falha.

**Referências na revisão inicial** — [AgentToolRegistry](../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) · [AgentToolRegistryTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) · [MongoDatabaseExportImportService](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) · [MongoDatabaseExportDefinitionsTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportDefinitionsTests.cs) · [MongoDatabaseDefinitionImportPreviewTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseDefinitionImportPreviewTests.cs).
