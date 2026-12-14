# Formatação de números, datas e argumentos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-02-005](../tasks/fase-02/OC-02-005-proteger-identidade-bson.md) · [OC-09-004](../tasks/fase-09/OC-09-004-verificar-paridade-de-formatos.md)

Separar cultura de apresentação de contratos técnicos. Não mudar representação de Extended JSON, UUID, instante persistido ou atalhos com a cultura da interface. Comparar a mesma carga serializada antes e depois da troca.

Analisar formatos compostos com parser compatível, inclusive {{ e }} escapados. Aceitar reordenação de argumentos. Detectar índice ausente, argumento inesperado e formato incompatível com o valor. Executar exemplos de data, decimal e plural por catálogo sem modificar cultura global de casos concorrentes.

**Referências na revisão inicial** — [IdentifierRepresentationService](../../../src/EsilvaSoft.KapibaraStudio.Core/IdentifierRepresentationService.cs) · [UuidCodecTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/UuidCodecTests.cs) · [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) · [LocalizationViewModelTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs).
