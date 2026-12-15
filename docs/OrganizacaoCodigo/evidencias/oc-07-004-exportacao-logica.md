# OC-07-004 — Exportação lógica do MongoDB

[Ficha](../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md) · [Fase 07](../09-Fases/fase-07.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

O fluxo de exportação já usava componentes próprios para manifesto, hashing e acesso a arquivos. O serviço ainda coordenava os gates, a leitura por cursor, a escrita incremental, o manifesto e o marcador de conclusão. O novo teste sintético cancela quando a primeira coleção já foi gravada e antes do manifesto. Ele verifica que o evento terminal não é publicado, que só o primeiro arquivo foi gravado até a solicitação de cancelamento e que a pasta incompleta é removida.

Após ajustar as asserções para os analisadores, o build Windows passou com zero avisos e erros. Os 57 casos selecionados de pedidos, definições e exportação/importação passaram antes da extração. A prova usa cursores, resultados e destinos descartáveis, sem acesso a MongoDB real.

[Fachada](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) · [Caracterização](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportImportTests.cs)

**Rastreabilidade local** oc-07-002-004-before-build.log e oc-07-002-004-before-unit.trx em `tmp/oc07-validation`.

## Extração e aceite

`MongoDatabaseExporter` assume a escrita incremental, o manifesto e a publicação por meio da fachada existente. O novo colaborador tem 435 linhas físicas. A fachada agora tem 1.133 linhas e continua coordenando a importação. As regras comuns de formato ficam em `MongoDatabasePackageFormat`. Astra conferiu os nove métodos movidos, a serialização Extended JSON canônica em UTF-8 sem BOM, o SHA-256 depois do flush e a ordem dos gates, notificações e marcador.

Os 57 casos passaram depois da extração, em build Windows sem avisos ou erros. A revisão identificou uma notificação inicial depois de criar o diretório e antes da proteção de limpeza. A nova prova reproduziu exatamente o diretório remanescente ao lançar na primeira notificação. A notificação passou para o bloco de limpeza existente. O teste confirmou a mesma exceção e o diretório liberado, e os 58 casos passaram em build Windows sem avisos ou erros. A remoção física do marcador é uma fronteira distinta da compensação em memória exercitada pela fixture. [Exportador](../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExporter.cs)

**Rastreabilidade local posterior** oc-07-004-first-progress-before.trx, oc-07-004-final-build.log e oc-07-004-final-unit.trx em `tmp/oc07-validation`.
