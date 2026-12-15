# OC-12-003 — Evidência de homologação desktop

[Ficha](../tasks/fase-12/OC-12-003-homologar-experiencia-desktop.md) · [Regressão Release v2](oc-12-002-regressao-windows-linux.md) · [Design system](../../MVP/04-design-system.md)

Em 15/12/2026, Terra e o orquestrador verificaram as superfícies do desktop com fontes de produção da revisão `01a067847275e31fc724b269009519c7c058605f`. A inspeção registra os recortes Headless e nativos e as ações que ainda requerem homologação.

## Renderização Headless

A regressão Release v2 arquivou, por sistema, 72 PNGs de navegação de arquivos, 72 de resultados e 36 de editor. Os originais estão sob `tmp/oc12-validation/windows-final-v2/ui-archive` e `tmp/oc12-validation/ubuntu-final-v2/ui-archive`; são artefatos locais ignorados, não garantia de retenção permanente. As seis pranchas de contato estão em `tmp/oc12-validation/{windows,ubuntu}-{files-navigation,result-panel,editor-undo}-contact.png`.

| Cenário | Idiomas | Temas | Tamanhos | Escalas | Observação |
| --- | --- | --- | --- | --- | --- |
| Navegação por arquivos, cada SO | pt-BR, en, es, zh-CN | claro, escuro | 960×620, 1366×768, 1920×1080 | 100%, 150%, 200% | 72 nomes únicos por SO; pranchas examinadas. |
| Resultados JSON/árvore e modais de documento, cada SO | pt-BR | claro, escuro | 3 tamanhos por superfície | 100%, 150%, 200% | 72 imagens por SO; não inferir cobertura dos outros idiomas. |
| Editor e documento somente leitura, cada SO | pt-BR | claro, escuro | 3 tamanhos por superfície | 100%, 150%, 200% | 36 imagens por SO; não inferir cobertura dos outros idiomas. |

As pranchas mostram composição geral e variação de tema e tamanho; sua redução não comprova legibilidade fina de cada imagem. Também foram examinados os originais Windows navegação zh-CN escuro 960×620 a 200%, Ubuntu modal JSON claro 600 a 200%, Windows editor escuro 960 a 200%. Nessas amostras, áreas principais e ações visíveis não apresentaram corte evidente. Não se verificou contraste medido, todos os estados de erro, texto longo ou cada original em resolução integral. Headless não comprova foco nativo, IME, leitor de tela ou seletor do sistema.

## Jornadas nativas e lacunas

| Ambiente e ação | Evidência e destinatário | Resultado e limite |
| --- | --- | --- |
| Windows, abertura e fechamento | Launcher `OC-12-003`, selecionado por PID e título. Primeira leitura CUA bloqueada e encerrada. Repetição Win32 sobre a própria janela. | Cliente de 1440×900 renderizado em pt-BR com tema escuro. O próprio processo encerrou com código 0 ao fechar pelo Windows. |
| Windows, Tab, Shift+Tab e F6 | Teclas emitidas com o primeiro plano confirmado para a janela sintética. Um PNG por etapa em `native-windows-ac0bb1a6bc3f4491a2019816a3567aed`. | Os quadros mostram foco no botão Conexões após Tab, em Resultados após Shift+Tab, no editor após o primeiro F6 e na busca do Explorer após o segundo. |
| Windows, Enter e Escape | Enter no botão Conexões e Escape na modal de 800×560 vinculada à janela proprietária do mesmo launcher. | A modal abriu com lista vazia e a janela principal voltou ao primeiro plano ao fechar. O quadro após Escape não evidencia contorno de foco no botão específico. [`ConnectionsWindow`](../../../src/EsilvaSoft.KapibaraStudio.Desktop/ConnectionsWindow.axaml) |
| Ubuntu WSLg, abertura, Shift+Tab e F6 | Cliente X11 de 1440×900 em pt-BR claro. Título, PID, janela visível e foco do cliente verificados pelo executor XTest. PNGs por etapa em `native-wsl-aCcDHm5b`. | Shift+Tab destacou Resultados. O primeiro F6 mostrou contorno e caret no editor. O segundo F6 transferiu o foco visível à busca lateral. O quadro de Tab não mostrou destino inequívoco. A janela fechou por `WM_DELETE_WINDOW` e o processo terminou com código 0. |
| Ubuntu WSLg, Escape na modal | A rotina de clique reteve a ação porque a janela filha retornada pelo X11 divergiu do alvo validado. O gesto ficou fora da matriz confirmada. | A abertura, o Escape e o retorno de foco desse diálogo continuam sem prova nativa no WSLg. |
| Ambos, seletor de arquivos e nomes acessíveis | Os launchers oferecem arquivo sintético e a suíte prova os nomes e trocas de cultura em Headless. | A seleção pelo diálogo do sistema e os nomes expostos à tecnologia assistiva no desktop precisam de ensaio próprio. |
| Ambos, IME e leitor de tela | A composição sintética foi aberta nas duas plataformas, com teclado de navegação. | Composição por IME e anúncios de leitor de tela aguardam ensaios com recursos ativos nas duas plataformas. |

Os launchers usam as Views do produto, repositório em memória, porta de arquivos restrita à raiz sintética e proxy Mongo que recusa chamadas inesperadas. O build Debug CPU passou nos dois sistemas. O launcher gerenciado `Validation.dll` tem SHA-256 `02a3d2e86a55c4e0a450573bbb942590a442422b0d627607ee3e9f8e2151102e`. O recorte nativo verifica a abertura, as teclas e as superfícies descritas. A regressão Release v2 verifica a matriz de renderização Headless. Os ensaios dispensaram MongoDB, modelos e credenciais reais.

Na primeira regressão Linux, ResultPanel e SyntaxHighlighting falharam em lote. Cada teste passou isolado e as duas fixtures juntas aprovaram 4/4 casos numa repetição. A [regressão Release v2](oc-12-002-regressao-windows-linux.md#passagem-final-em-15122026) aprovou toda a matriz com os dois métodos em processos separados. A causa da primeira oscilação permanece inconclusiva.

Os frames nativos e logs de comandos ficam sob `tmp/oc12-validation/native-windows-ac0bb1a6bc3f4491a2019816a3567aed`, `native-windows-918e0a4e4e384171a3888d9f3bda3949` e `native-wsl-aCcDHm5b`. O registro da tentativa de modal WSLg está em `native-wsl-YUZEGr1i`. Sol revisou a rastreabilidade dos PNGs, a seleção pela janela sintética e a classificação das lacunas. O aceite da ficha cobre a matriz e os impedimentos registrados. A homologação nativa restante diz respeito ao seletor, à tecnologia assistiva, ao IME e ao diálogo no WSLg.
