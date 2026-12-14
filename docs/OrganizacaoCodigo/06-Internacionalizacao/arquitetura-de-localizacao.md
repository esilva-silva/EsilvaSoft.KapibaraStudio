# Resolução independente da apresentação

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-09-001](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) · [OC-09-003](../tasks/fase-09/OC-09-003-extrair-resolucao-de-traducoes.md)

Conservar LocalizationViewModel.Current, Language, indexador, TranslationKeys, HasTranslation, Resolve, Format, ResolveOperationText e notificações durante a transição. A resolução consulta catálogos imutáveis e a apresentação observa idioma e reavalia bindings. Manter o serviço no Desktop enquanto o único cliente estiver ali.

ApplicationLanguages.DefaultCode é pt-BR. Normalize usa en para valores inválidos ou ausentes. Resolve rejeita chave vazia, consulta idioma ativo, tenta inglês e devolve [[chave]] se ambos falharem. HasTranslation examina diretamente o idioma normalizado. Testar cada caminho sem alterar preferência persistida.

**Referências na revisão inicial** — [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) · [LocalizationViewModelTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs) · [LocExtension](../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs).
