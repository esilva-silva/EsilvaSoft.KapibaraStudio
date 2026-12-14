# Fontes de texto e pontos de risco

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-00-006](../tasks/fase-00/OC-00-006-auditar-idiomas-e-chaves.md) · [OC-09-001](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md)

ApplicationLanguages define pt-BR como inicial, en para código inválido, es e zh-CN adicionais. LocalizationViewModel concentra dicionários e tuplas que escrevem nas quatro tabelas. Há concatenação com Branding.ProductName. Uma busca apenas por inicializadores perderia textos.

TranslationKeys deriva do inglês. Comparar a união das chaves dos quatro idiomas antes da resolução para enxergar ausências e sobras. Conferir a ordem de inicialização e as sobreposições. LocExtension cria o binding no arquivo LocalizationExtension.cs. Testar também ResolveOperationText e nomes acessíveis já exibidos. A paridade ainda requer execução.

**Referências na revisão inicial** — [LocalizationViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/LocalizationViewModel.cs) · [LocalizationViewModelTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/LocalizationViewModelTests.cs).
