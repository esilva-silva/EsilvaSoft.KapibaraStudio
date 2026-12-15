# Nomes acessíveis e textos extensos

[Seção](README.md) · [Plano](../PLANO-MESTRE.md) · [OC-09-006](../tasks/fase-09/OC-09-006-atualizar-nomes-acessiveis.md) · [OC-12-003](../tasks/fase-12/OC-12-003-homologar-experiencia-desktop.md)

Alternar idioma com preferências abertas e conferir seletor, nome de tema, estados do agente, botões e dicas. Atualizar o nome exposto à automação junto ao texto, preservando foco e tecla de acesso. Permitir quebra e rolagem local sem esconder confirmação.

Usar [matriz de interface](../05-Testes/testes-de-interface.md). Conferir acentos, glyphs chineses, fonte ampliada e contraste. Registrar leitor, plataforma e jornada quando o teste for nativo.

Na janela de licenças, os rótulos visíveis e os nomes de automação usam as mesmas chaves de idioma. O conteúdo de avisos disponibilizado com o pacote conserva o texto e os links. Reaproveite o binding ao atualizar outros nomes de controles, com a janela aberta durante a prova. [Exemplo verificado](../evidencias/oc-09-006-nomes-de-licencas.md)

**Referências na revisão inicial** — [LocExtension](../../../src/EsilvaSoft.KapibaraStudio.Desktop/LocalizationExtension.cs) · [WorkspaceLocalizationRenderingTests](../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/WorkspaceLocalizationRenderingTests.cs) · [WorkspaceViewModel](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/WorkspaceViewModel.cs).
