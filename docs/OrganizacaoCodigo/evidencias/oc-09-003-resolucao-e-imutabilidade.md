# OC-09-003 — Resolução e imutabilidade do catálogo

[Ficha](../tasks/fase-09/OC-09-003-extrair-resolucao-de-traducoes.md) · [Fase 09](../09-Fases/fase-09.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

O índice e `Resolve` já delegam a consulta a `LocalizationResolver`. O resolutor normaliza o idioma, busca primeiro no catálogo selecionado, tenta inglês e exibe `[[chave]]` ao esgotar as duas buscas. `HasTranslation` consulta somente o catálogo da cultura normalizada.

A prova nova demonstrou que os dois níveis do catálogo aceitavam a conversão para `IDictionary` seguida de atribuição. A referência de idioma e o mesmo texto foram atribuídos novamente para reproduzir o problema sem mudar o catálogo de referência. A seleção aprovou 49 casos e reproduziu um teste com quatro asserções vermelhas, duas para cada nível. O build passou sem avisos ou erros. [Resolvedor](../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationResolver.cs) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationEffectiveCatalogCharacterizationTests.cs)

**Rastreabilidade local** `oc-09-003-before-build.log` e `oc-09-003-before.trx` em `tmp/oc09-validation`.

## Proteção e aceite

O carregador agora publica um `ReadOnlyDictionary` para as traduções de cada idioma e outro para o mapa de idiomas. Os dicionários de base permanecem internos à construção. A ordem de consulta e de notificação segue o índice e os comparadores continuam ordinais. Terra conferiu o recorte, o cache e o fallback.

O build passou com zero avisos e erros. Passaram os 50 unitários, a integração explícita de snapshots e 20 integrações selecionadas. Os dois snapshots repetiram os SHA-256 anteriores. Os PNGs de Arquivos a 960×620 e 100% nos quatro idiomas mostraram rótulos localizados e o mesmo script com Extended JSON. O nome longo da pasta e o caminho do rodapé ficam truncados na lateral estreita. A inspeção visual dessa rodada usou o tema claro. [Migração e hashes](oc-09-002-recursos-incorporados.md)

**Rastreabilidade posterior** `oc-09-003-after-build.log`, `oc-09-003-after.trx`, `oc-09-003-snapshot.trx`, `oc-09-003-parity.log` e `oc-09-003-integration.trx` em `tmp/oc09-validation`. PNGs nos diretórios `render-24d090049041450d933bc5bcaab1cb8f`, `render-04c8c74cf0b042b49191bec43cc55f2a`, `render-98a050a5beba4498885a626e3860cf74` e `render-ce91a6926e2843dcb6b1cc603b325d13`.
