# Preferências e valores padrão

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-08-006](../tasks/fase-08/OC-08-006-preservar-preferencias-e-atalhos.md) · [OC-09-003](../tasks/fase-09/OC-09-003-extrair-resolucao-de-traducoes.md)

Separar valor persistido de legenda. Serializar código do idioma e identificador estável do tema. Ao abrir preferências preservar alterações em rascunho até decisão de salvar ou descartar. Se uma opção estiver indisponível exibir motivo e valor efetivo.

Distinguir primeiro uso, configuração legada e corrupção. Inicializar idioma em pt-BR, normalizar código inválido para en e manter sessão ilegível intacta. Validar configuração em uma fronteira antes de entregá-la aos adaptadores.

**Referências na revisão inicial** — [PreferencesViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/PreferencesViewModel.cs) · [PreferencesWindowTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/PreferencesWindowTests.cs) · [LocExtension](../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) · [ApplicationLanguageTests](../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ApplicationLanguageTests.cs).
