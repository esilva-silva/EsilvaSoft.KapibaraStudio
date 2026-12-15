# OC-07-005 — Prévia lógica de importação

[Ficha](../tasks/fase-07/OC-07-005-separar-previa-de-importacao.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

A prévia de definições já tem um colaborador próprio. A prévia lógica, os leitores de manifesto e o cálculo do fingerprint conviviam com o fluxo que aplica a importação. A caracterização usa o pacote v3 gerado por fakes, com leitura incremental e nenhuma alteração em arquivos, índices, documentos ou checkpoints durante a prévia.

O novo teste calcula um fingerprint estável e muda os bytes de um arquivo do pacote sem atualizar seu hash. A prévia recusa a alteração por SHA-256 e identifica o arquivo antes de obter um cliente de banco. Os casos existentes exercitam a mudança do conjunto de namespaces de destino, da geração do perfil e da política entre prévia e aplicação. Para definições, a seleção também cobre colisões, dependências ausentes e ciclos.

O build Windows passou com zero avisos e erros. Os 59 casos selecionados passaram antes da extração. [Fachada](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) · [Prévia de definições](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseDefinitionImportPreview.cs) · [Prova lógica](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportImportTests.cs)

**Rastreabilidade local** oc-07-005-before-build.log e oc-07-005-before-unit.trx em `tmp/oc07-validation`.

## Extração e aceite

A fachada mantém a assinatura. `MongoLogicalDatabaseImportPreview` valida o pedido, abre o manifesto, calcula hashes dos arquivos por stream e consulta os nomes e tipos de namespaces antes de retornar a prévia. Os auxiliares de manifesto, validação, destino e fingerprint continuam compartilhados com a aplicação. A prévia de definições e os caminhos de escrita e retomada conservam seus fluxos.

Astra confirmou a ordem das verificações, a mesma vinculação ao perfil, à geração e ao destino e a ausência de despacho de escrita ou checkpoint. A prévia ainda faz leituras de metadados do destino. A validação completa do BSON pertence ao caminho de aplicação. Os mesmos 59 unitários passaram após a extração, com build Windows sem avisos ou erros. [Colaborador](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoLogicalDatabaseImportPreview.cs)

**Rastreabilidade local posterior** oc-07-005-007-unit-build.log e oc-07-005-after-unit.trx em `tmp/oc07-validation`.
