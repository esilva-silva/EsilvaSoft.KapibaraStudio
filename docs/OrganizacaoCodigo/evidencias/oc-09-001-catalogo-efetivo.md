# OC-09-001 — Catálogo efetivo antes dos recursos JSON

[Ficha](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) · [Fase 09](../09-Fases/fase-09.md)

**Ambiente** Windows, SDK .NET 10.0.405, 14/12/2026. Revisão base `2f00200` com os lotes anteriores no workspace.

## Caracterização

O catálogo efetivo resulta da tabela base de cada cultura seguida pelas tuplas de workspace e ferramentas, agentes e contas de agentes, nessa ordem. A prova enumera diretamente o catálogo após a inicialização estática, verifica tradução explícita em cada cultura e compara a resolução pública com o valor direto. O inventário executado encontrou 2.169 chaves por idioma e 8.676 valores no total. A coleção pública anterior mostrava 118 chaves, pois era criada antes da mesclagem das tuplas.

| Idioma | Chaves efetivas | Presença explícita e valor direto |
| --- | ---: | --- |
| pt-BR | 2.169 | Confirmados |
| en | 2.169 | Confirmados |
| es | 2.169 | Confirmados |
| zh-CN | 2.169 | Confirmados |

As quatro chaves com marca são `updateReady`, `updatePackageManagedTitle`, `updateReadyPrompt` e `aiCatalogContextContract`. Os 16 valores contêm o nome efetivo de `Branding.ProductName`. A prova de presença foi executada com o catálogo existente.

A seleção aprovou 35 testes e reproduziu uma falha esperada de paridade entre a API pública e o catálogo efetivo. A compilação inicial detectou CA1869 na fixture. O build de referência reaproveitou a configuração do serializador e passou com zero avisos ou erros. [Catálogo](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/DesktopLocalizationCatalog.cs) · [Fixture](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationEffectiveCatalogCharacterizationTests.cs)

**Rastreabilidade local** `tmp/oc09-validation/oc-09-001-before.trx` e `oc-09-001-baseline-build.log` na mesma pasta. Snapshot ordinal, UTF-8 sem BOM, em `tmp/oc09-validation/before/localization-effective-snapshot.json`. SHA-256 `95317F85C777A79202720E7BF7A779711C7D2CC4FC2BA16718965D8C87B4C3E7`.

## União pública e aceite

`TranslationKeys` mantém a assinatura `IReadOnlyCollection<string>` e materializa a união após a inicialização. A ordem começa pela inserção inglesa, com as 118 chaves base no início. O arquivo de ordem gerado separadamente contém as 2.169 chaves na sequência observada na API. Sol comparou essa sequência com o índice proposto para os recursos. A classificação preliminar por domínio foi reconciliada com a união direta das quatro culturas, com referência à declaração vencedora e aos locais candidatos de uso.

Os 36 unitários passaram e o snapshot depois do recorte tem o mesmo SHA-256 da linha de base. A execução que capturou a ordem também aprovou 36 unitários. As seis integrações Headless passaram. As provas verificaram rótulos, nomes acessíveis dos controles do workspace, preservação do script e tradução de erro sem repetir a consulta.

Foram inspecionados PNGs de Preferências e Arquivos nos quatro idiomas, a 960 de largura e 100%. Ações e rótulos acompanharam o idioma. O nome de pasta longo e o caminho no rodapé ficam truncados na lateral estreita. A evidência de nomes acessíveis vem das asserções da fixture. Leitor de tela e DPI nativos têm validação própria. [Fixture de Arquivos](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceLocalizationRenderingTests.cs)

**Rastreabilidade posterior** `oc-09-001-after.trx`, `oc-09-001-snapshot-parity.log`, `oc-09-001-order.trx` e `oc-09-001-rendering.trx` em `tmp/oc09-validation`. Snapshot e ordem em `after-oc-09-001/` na mesma pasta. PNGs de Preferências em `render-143ba50f49f34b7786ba435ba0233ad9`. PNGs de Arquivos em `render-e5aa27ef98ee4541955e43a033ca9be3`, `render-5726f33e86bd4164ab2a8ed4b071c335`, `render-ab839f9955be4ec39239133b69ce1268` e `render-882dbaf38886474bae0dfc4971e3bc3e`.

Na migração seguinte, a guarda de isolamento apontou a emissão de arquivos no caminho opt-in da fixture unitária. As comparações em memória continuaram em UnitTests e a emissão foi movida para uma integração explícita. Passaram 38 unitários, 15 guardas e a execução explícita. Os dois arquivos emitidos conservaram as somas SHA-256 anteriores. [Prova posterior](oc-09-002-recursos-incorporados.md) · [Fixture explícita](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/LocalizationCatalogSnapshotIntegrationTests.cs)
