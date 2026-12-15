# Recursos JSON por idioma e contexto

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-09-001](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) · [OC-09-002](../tasks/fase-09/OC-09-002-incorporar-recursos-json.md) · [OC-09-004](../tasks/fase-09/OC-09-004-verificar-paridade-de-formatos.md)

O projeto Desktop incorpora `Localization/<idioma>/<contexto>.json` como `EmbeddedResource`. Cada idioma tem `common.json` para ações gerais, `connections.json` para perfis, `workspace.json` para abas, `agents.json` para chat, `settings.json` para preferências e `errors.json` para falhas. São 24 catálogos UTF-8 para pt-BR, en, es e zh-CN. O recurso de metadados `Localization/key-order.json` mantém a ordem observável de `TranslationKeys`.

Os catálogos usam objetos planos de chave para texto. O catálogo comum de pt-BR inclui `"save": "Salvar"`. Mantenha cada chave na mesma família em todos os idiomas e conserve sua grafia. O carregador compara chaves ordinalmente, rejeita nomes repetidos e detecta divergência entre as famílias e o índice. Os nomes de manifesto incluem a cultura completa com `WithCulture=false`, como `EsilvaSoft.KapibaraStudio.Desktop.Localization.pt-BR.common.json`.

Ao adicionar uma chave, inclua os quatro textos na família correspondente e a chave uma vez ao final do índice. A prova confere os valores diretos de cada idioma e a resolução do pacote a partir de outro diretório. O carregador expande `@@ProductName@@` apenas nas quatro mensagens que já usavam a marca dinâmica. Valide também os parâmetros de formatação antes do fallback, usando inglês como referência. [Prova da migração](../evidencias/oc-09-002-recursos-incorporados.md)

**Referências na revisão inicial** — [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) · [LocalizationViewModelTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs).
