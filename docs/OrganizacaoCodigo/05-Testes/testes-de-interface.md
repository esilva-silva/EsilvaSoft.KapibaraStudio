# Avalonia, renderização e interação

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-08-007](../tasks/fase-08/OC-08-007-validar-layout-responsivo.md) · [OC-09-006](../tasks/fase-09/OC-09-006-atualizar-nomes-acessiveis.md) · [OC-12-003](../tasks/fase-12/OC-12-003-homologar-experiencia-desktop.md)

Aplicar o [design system](../../MVP/04-design-system.md) e as [regras do Desktop](../../../src/EsilvaSoft.KapibaraStudio.Desktop/AGENTS.md). Renderizar claro e escuro, pt-BR, en, es e zh-CN, 960×620, 1366×768 e 1920×1080, escalas 100%, 150% e 200%. Inspecionar PNGs reais, inclusive erro, texto longo, desconexão e somente leitura.

Registrar cortes e foco por cenário. Verificar alvo Cancelar de pelo menos 28, rolagem local, retorno de modal e F6. Validar separadamente teclado, IME, leitor de tela e diálogos nativos em Windows e Linux. Não alterar goldens para ocultar falhas.

**Referências na revisão inicial** — [MainWindow](../../../src/EsilvaSoft.KapibaraStudio.Desktop/MainWindow.AgentPanel.cs) · [WorkspaceRenderingTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceRenderingTests.cs) · [LocExtension](../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) · [WorkspaceLocalizationRenderingTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceLocalizationRenderingTests.cs) · [WorkspaceViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceViewModel.cs).
