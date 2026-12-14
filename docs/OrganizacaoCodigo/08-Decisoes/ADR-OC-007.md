# ADR-OC-007 — Catálogos incorporados

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-09-001](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) · [OC-09-002](../tasks/fase-09/OC-09-002-incorporar-recursos-json.md)

**Estado** — Diretriz do plano de reorganização. A adoção em código exige evidência. Permanecem válidas as [decisões do MVP](../../MVP/08-decisoes-vigentes.md).

## Contexto

Textos e apresentação estão concentrados em LocalizationViewModel.

## Decisão e alternativa

Propor JSON por contexto e idioma com resolução compatível. Arquivos externos soltos dependeriam do diretório de instalação e poderiam faltar.

## Consequência

Conferir pacote publicado, sobreposições e desempenho de carregamento.

**Referências na revisão inicial** — [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) · [LocalizationViewModelTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs).
