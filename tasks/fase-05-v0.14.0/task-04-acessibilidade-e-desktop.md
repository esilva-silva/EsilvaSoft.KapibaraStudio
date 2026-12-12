# F05-T04 — Validar acessibilidade e desktop nativo

**Estado de execução:** rodadas de renderização e Windows nativo em 16–17/11/2026. Aceite em aberto. **Versão-alvo:** v0.14.0.

**Requisitos relacionados:** MVP-001..015. **Entregas oficiais:** F05-E04.

[Índice da fase](README.md) · [Critérios da fase oficial](../../docs/MVP/fases/fase-05-v0.14.0.md)

## Objetivo e dependências

Validar acessibilidade e desktop nativo, completando as lacunas descritas abaixo e reaproveitando implementação e aceites existentes. Não incluir funcionalidades de Melhorias, novos providers ou retomada de superfícies retiradas.

**Depende de:** [F05-T01](../fase-05-v0.14.0/task-01-matriz-de-suporte.md), [F05-T03](../fase-05-v0.14.0/task-03-falhas-e-concorrencia.md).

**Gate da fase:** Entregas funcionais e atualização das fases anteriores verificadas nos critérios aplicáveis.

## Referências obrigatórias

- [Regras do repositório](../../AGENTS.md)
- [Regras comuns e comandos](../README.md#regras-comuns-de-validação)
- [Catálogo e estado](../../docs/MVP/02-requisitos-e-estado.md)
- [Arquitetura e invariantes](../../docs/MVP/03-arquitetura-e-invariantes.md)
- [Design system](../../docs/MVP/04-design-system.md)
- [Validação e evidências](../../docs/MVP/06-validacao-e-evidencias.md)
- [Baseline histórica](../../docs/MVP/09-baseline-de-validacao.md)
- [Distribuição e suporte](../../docs/MVP/07-distribuicao-e-suporte.md)

## Execução

- [ ] Executar Windows/Linux gráficos com teclado físico/layouts/IME, Tab/Shift+Tab/F6, foco, clipboard e diálogos nativos.
- [ ] Validar leitor de tela nas jornadas, nomes/estados acessíveis, modais, painel agente e retorno à origem.
- [ ] Cobrir dimensões 960×620, 1366×768 e 1920×1080, escalas 100/150/200%, claro/escuro e quatro idiomas conforme design system.
- [ ] Gerar e inspecionar PNGs reais dos estados alterados; validar texto longo, rolagem, contraste e ações alcançáveis sem mascarar regressões com goldens.
- [ ] Corrigir defeitos comprovados no escopo, validar o impacto e atualizar os documentos oficiais afetados; não encerrar somente com outro plano quando houver implementação necessária.
- [ ] Registrar evidências e limitações pelo procedimento oficial, sem transportar contagens antigas como resultado do checkout.

## Aceite e validação

Matriz visual e jornadas nativas têm resultados separados e artefatos; Headless não é usado como homologação de acessibilidade, IME ou diálogos.

- **Automatizável:** executar testes relevantes de comportamento/falha quando houver alteração de código e os checks das regras comuns. Para trabalho somente documental, verificar links e diff; não alegar testes do produto.
- **Real/nativo:** executar os cenários reais especificados nesta tarefa com ambiente identificado; separar MongoDB/modelo/runtime oficial de mocks e desktop nativo de Headless. Quando a tarefa apenas prepara uma matriz ou reconcilia evidências, não apresentar essa preparação como homologação.
- **Conclusão:** todos os critérios obrigatórios desta tarefa devem estar aprovados e vinculados às entregas oficiais. Critério inaplicável exige justificativa; falho, ignorado ou não exercitado permanece aberto.

## Registro de execução

| Campo | Registro |
| --- | --- |
| Snapshot e alterações locais | Checkout `1810888` com patches locais das Fases 02, 04 e 05, Debug/net10.0. Rodadas antes e depois do vínculo de acessibilidade do `TabItem`. |
| Data, responsável, ambiente e versões | 16/11/2026, Codex, Windows x64 build 26300, Avalonia `12.1.2`, AvaloniaEdit `12.0.0`. |
| Renderização | Doze casos passaram antes e depois. O workspace e Arquivos foram exercitados em 960×620, 1366×768 e 1920×1080, nas escalas 100/150/200%, tema claro e escuro. Casos adicionais cobriram rolagem de argumentos do Copilot e revisão de propostas. Foram gerados 86 PNGs na repetição. |
| Inspeção visual | Foram inspecionados PNGs do workspace em 960×620 nos temas claro a 100% e escuro a 200% antes e depois, além da revisão de propostas escura a 200% e dos argumentos do Copilot claros a 200% na primeira rodada. As ações e áreas de rolagem permaneceram visíveis nas amostras. |
| Artefatos | `tmp/fase05-desktop/render.log`, `after/render.log` e as pastas `ui-evidence` correspondentes. Consulta de teclado em `tmp/fase05-t01-mongo/native-keyboard-layout.log`. |

### Teclado e automação no Windows nativo

O teste explícito da API de teclado do Windows passou com o layout ativo compatível com ABNT2. A posição física `Slash` reportou ponto e vírgula e `Shift` reportou dois-pontos; `Semicolon` reportou `ç` e `Ç`; `IntlRo` reportou barra e interrogação. A API consultou o layout da thread do teste. IME, digitação física e o acionamento do autocomplete por esse atalho continuam em aberto.

A prova gráfica abriu `MainWindow` com o backend nativo do Windows e proprietário LiteDB sintético em `tmp/fase05-desktop`, usando um host de teste local. `Ctrl+O` exibiu o seletor nativo **Abrir script**. `Escape` encerrou o seletor sem abrir arquivo. `Tab` levou o foco para **Conexões**, e `Shift+Tab` retornou ao grupo de resultados. A prova verificou o cancelamento do seletor. Seleção, gravação e clipboard continuam pendentes.

Antes da correção, a árvore Windows UI Automation expunha `WorkspaceTabViewModel` no `TabItem`, com `Console` apenas em um elemento filho. O tema do contêiner da aba passou a vincular o título e o destino. A repetição nativa reportou `Console` e a descrição `Sem conexão › Escolha um banco`. A fixture `WorkspaceRenderingTests` confirmou o título e destino da aba de coleção e passou com a matriz visual.

Ao acionar `F6` rumo ao editor no perfil vazio, a árvore inicial retornou foco em um elemento genérico. O editor não apareceu com seu nome na árvore. [Relato de acessibilidade no AvaloniaEdit](https://github.com/AvaloniaUI/AvaloniaEdit/issues/541)

### Atalhos nativos no layout brasileiro

Em 17/11/2026, no Windows x64 build 26300, a janela principal foi aberta pelas bibliotecas do ZIP `0.14.0-f05.5`, SHA-256 `17B0D0E5BC407229C30C377192AED8039B1BB9F976FE23DEF5C384EE833A9620`. A sonda usou dois workspaces LiteDB descartáveis. As teclas foram enviadas por `SendInput` com scan codes, condicionadas ao HWND da janela sintética em primeiro plano. O layout ativo `0xF0100416` traduziu as posições `0x35` e `0x27` para `;` e `ç`, respectivamente.

| Cenário | Resultado observado |
| --- | --- |
| Atalho padrão | `Ctrl+Espaço` abriu a lista contextual. `Esc` fechou a lista e preservou `db.`. `Ctrl+.` deixou a lista fechada e o rascunho intacto. |
| Override persistido `Ctrl+.` | A sessão carregou o override. `Ctrl+.` abriu a lista e `Esc` fechou. `Ctrl+Espaço` deixou a lista fechada e produziu um espaço no editor com o layout ativo. |
| Atalho de IA | `Ctrl+;` mostrou o aviso **IA desabilitada nas preferências** sem inserir pontuação. `Ctrl+Ç` preservou o texto e deixou a lista fechada. A fixture manteve a geração local desabilitada. |
| Foco e acento | `F6` levou o foco a **Buscar nos itens carregados** no Explorer vazio e voltou ao editor. A tecla morta de acento agudo deixou o texto vazio até o scan code de `a`, que confirmou `á`. |

O Microsoft IME japonês estava registrado no sistema, com `GetProfile` retornando o perfil desabilitado. A chamada de ativação restrita ao processo, com adiamento para outro idioma de entrada, e sua desativação retornaram sucesso. A sessão de prova permaneceu em pt-BR. Composição por IME, seleção de candidatos, teclado físico, outros layouts e leitor de tela permanecem abertos. [Escopo e adiamento da ativação TSF](https://learn.microsoft.com/en-us/windows/win32/api/msctf/nf-msctf-itfinputprocessorprofilemgr-activateprofile)

Em `tmp/fase05-candidate-f05.5/`, os logs `native-keyboard-default.log`, `native-keyboard-override.log` e `native-keyboard-ime-preflight.log` guardam os resultados. Foram inspecionadas as capturas da área cliente em primeiro plano a 150%, com a lista contextual alinhada ao editor. `default-screen-keyboard-ai-disabled.png` tem SHA-256 `94BB886A7F88F28BC7CEA2ED1751F4C979FA6BF1FD99DCC03C91AE9D07AC1B2E` e `override-screen-keyboard-completion.png` tem SHA-256 `705DA0A9251A3118206DFDC813F8F9367F98EECACF7552641DF3D472082A60FD`. A captura fora da tela pelo `RenderTargetBitmap` deslocou o conteúdo da lista em relação à borda. A captura dos pixels da janela confirmou o posicionamento exibido ao usuário.

### Valor acessível do editor e retorno do foco

Em 16/11/2026, uma nova compilação Debug do mesmo checkout acrescentou um peer de automação ao `MongoTextEditor`. Em janela nativa Windows com dados sintéticos, a UI Automation passou a reportar **Editor de script ou consulta** como campo editável, com o texto do editor disponível em `ValuePattern`. A prova escreveu um comentário sintético pela automação e releu o valor atualizado. O resultado em JSON foi exposto como campo somente leitura. A fixture Headless confirmou que a alteração acessível atualiza a aba, mantém o vínculo para alterações posteriores e é recusada quando o editor está somente leitura. [Peer de referência do Avalonia 12.1.2](https://github.com/AvaloniaUI/Avalonia/blob/12.1.2/src/Avalonia.Controls/Automation/Peers/TextBoxAutomationPeer.cs)

Depois de expor o foco real do editor, a segunda pressão de `F6` ainda mantinha o foco nele com a lateral vazia. O fluxo passou a focar o item selecionado ou o primeiro item visível da árvore e, quando não há item, um controle do painel. Na repetição nativa, `F6` entrou no editor e saiu para **Buscar nos itens carregados** em Conexões e **Abrir pasta** em Arquivos. O caso com seleção no Explorer povoado foi verificado no teste Headless, que confirmou o retorno ao mesmo item e preservação da seleção.

Quatorze testes focais passaram, incluindo a matriz de renderização, o Console e as asserções do editor e do foco. Foram inspecionados os PNGs da revisão em tema claro a 100% e escuro a 200% na janela de 960×620. Registros em `tmp/fase05-desktop/editor-focus/render.log` e `ui-evidence` na mesma pasta. A correção cobre nome, foco, estado de edição e valor integral. A navegação por linha, seleção e anúncio por leitor de tela, clipboard, IME, Linux nativo e o candidato final permanecem em aberto.

### Painel Arquivos nos quatro idiomas

Em 16/11/2026, no checkout `1810888` com os patches locais, a fixture `WorkspaceLocalizationRenderingTests` reproduziu rótulos visíveis e nomes acessíveis em português após a troca para inglês, espanhol e chinês simplificado. O caso em português passou. O painel passou a usar o catálogo de tradução, inclusive para o estado da pasta. Os caminhos e o texto do script são preservados. Um ensaio com largura mínima de 160 no seletor de idioma levou o último botão da barra para fora da janela de 960 em espanhol. O seletor ajusta a largura ao conteúdo com mínimo de 132.

No Windows x64, a compilação Debug terminou com zero avisos e 30 testes focais passaram. A matriz gerou 72 PNGs do painel para quatro idiomas, três tamanhos (960×620, 1366×768 e 1920×1080), três escalas (100%, 150% e 200%) e dois temas. Foram inspecionados PNGs em 960×620 a 100% nos quatro idiomas, com português e espanhol no tema claro e inglês e chinês simplificado no escuro. A janela gráfica Windows com perfil sintético confirmou o nome completo **Português (Brasil)**, os rótulos de Arquivos em espanhol e chinês simplificado e a preservação do texto no editor durante a troca. A UI Automation também expôs o nome do editor em chinês simplificado.

Registros em `tmp/fase05-desktop/localization-before/render.log`, `localization-after/render.log` e `localization-final/render.log`. Os PNGs dessa rodada estão em `localization-final/ui-evidence` sob a mesma pasta. Nessa execução, o tema **Sistema**, a mensagem de resultado ainda não executado e mensagens de estado já exibidas no rodapé permaneceram em português em outras localidades.

### Tema, resultados e rodapé após troca de idioma

Em 16/11/2026, no checkout `1810888` com alterações locais, a repetição validou a troca de idioma com a aba já aberta e após a conclusão do carregamento de conexões. Nos quatro idiomas, o seletor apresentou o nome esperado, o tema escuro persistiu com o identificador existente `Escuro`, e o script conservou o mesmo texto. A mensagem de resultado ainda não executado mudou nas apresentações JSON e em árvore. O rodapé atualizou o estado, a descrição da operação concluída e o aviso de rascunhos já exibido. As descrições acompanhadas pelo `WorkspaceService` preservam o texto de origem para nova resolução, inclusive o sufixo de conclusão. Descrições de outros produtores ainda podem apresentar o texto fixado no início da operação.

No Windows x64 build 26300, a compilação Debug terminou com zero avisos e erros. Passaram 48 testes focais de localização, renderização, progresso e persistência. A suíte de unidade registrou 3.830 aprovados, zero falhas e 20 ignorados. A matriz Headless gerou 72 PNGs para os quatro idiomas, dimensões 960×620, 1366×768 e 1920×1080, escalas de 100%, 150% e 200% e temas claro e escuro. Foram inspecionadas amostras de 960×620 a 100%, em português e espanhol no claro e em inglês e chinês simplificado no escuro. O VSTest isolado foi anulado por falha de comunicação com o testhost. A repetição no host produziu os resultados acima.

Na janela Windows nativa com perfil sintético, a troca de espanhol para chinês simplificado atualizou o valor visual do tema, a mensagem de resultado vazio antes da execução e o rodapé em estado de repouso. A UI Automation expôs **主题** como nome do seletor e **跟随系统**, **浅色** e **深色** como nomes das opções. A prova manteve o comentário sintético no editor. Registros em `tmp/fase05-desktop/localization-states/render-native-host.log`, `unit-native-host.log` e `ui-evidence`. A seção seguinte registra a repetição da prova para o seletor fechado e os diálogos de arquivo.

### Seleção e gravação de script em diálogos nativos

Em 16–17/11/2026, no Windows x64 build 26300 e no checkout `1810888` com alterações locais, a janela Debug com perfil sintético abriu o seletor nativo com `Ctrl+O`. A primeira prova entrou com o caminho no campo **Nome**. Na repetição, selecionou `origem ação.js` pela lista do diálogo. O arquivo abriu em aba de texto sem conexão e a UI Automation confirmou o script sintético com caracteres acentuados e chineses. `Ctrl+Shift+S` abriu o seletor nativo de **Salvar como** e gravou dois destinos novos em `tmp/fase05-desktop/native-file-dialogs`. Cada destino tornou-se o título da respectiva aba.

O esperado era preservar byte a byte o texto da origem ao gravar outra cópia. Os três arquivos têm 82 bytes, BOM UTF-8 `EFBBBF`, duas quebras CRLF e SHA-256 `F6B57C5B872BCC9DEC8DF4AB63504DCB18E7A284E82128A571C3B27883997F91`. A comparação está em `tmp/fase05-desktop/native-file-dialogs/roundtrip.json`.

Na primeira execução, com a interface em chinês simplificado, o filtro do produto no seletor de gravação aparecia como **Arquivo de texto**. O seletor de tema fechado expunha o nome da classe `WorkspaceThemeOption` como valor acessível. Depois de recompilar, a repetição mostrou **文本文件** no filtro nativo e a UI Automation informou **跟随系统** como valor do seletor fechado. Os controles fornecidos pelo Windows continuaram no idioma do sistema. O nome de arquivo sugerido `sem-titulo.txt` continuou fixo em português.

A compilação da solução terminou com zero avisos e erros. Passaram 27 testes focais de adaptador de texto, Arquivos e localização. A matriz gerou 72 PNGs do workspace nos quatro idiomas. Foi inspecionada a amostra em chinês simplificado no tema escuro a 100% em 960×620. Logs e PNGs em `tmp/fase05-desktop/native-file-dialogs/integration.log` e `ui-evidence` na mesma pasta.

A prova cobre seleção e gravação de script em Windows x64. Permanecem em aberto as jornadas com leitor de tela, teclado físico, IME e clipboard, outras combinações de diálogos e ambientes gráficos e a repetição no candidato final.

### Seletor do orçamento de raciocínio

Em 17/11/2026, a abertura do painel Agente IA em Windows x64 com os assemblies do ZIP `0.14.0-f05.1` e um perfil sintético mostrou uma `InvalidCastException` em vermelho no seletor de orçamento. A UI Automation leu a mesma exceção como descrição acessível. O controle enviou uma seleção nula ao trocar a lista de opções, e o vínculo tentava gravá-la diretamente em uma propriedade `int`.

O seletor agora aceita uma seleção temporariamente nula e só grava uma opção disponível. O orçamento salvo continua representado como inteiro. O teste Headless selecionou 2048, mudou para um provedor sem orçamento e voltou ao provedor original. A escolha foi recuperada e a validação do controle ficou sem erro. O build Debug terminou com zero avisos e erros. Passaram 20 testes focais de painel, preferências, catálogo e conta. Foram inspecionados os PNGs do painel de 380 unidades em tema claro e escuro. Registros `tmp/fase05-desktop/reasoning-budget/integration.log` e `ui-evidence` na mesma pasta.

Na repetição nativa com o build corrigido, o seletor reportou `512` e aceitou `1024`, sem erro visual ou na árvore de UI Automation. A correção foi incluída nos quatro pacotes do [candidato `0.14.0-f05.2`](task-05-correcoes-e-consolidacao.md#candidato-portátil-0140-f052).

O executável Linux x64 desse candidato foi aberto em Ubuntu WSL 2/Xvfb com perfil sintético. O painel aberto por `Ctrl+Shift+A` exibiu o orçamento `512` sem a exceção e o processo encerrou normalmente. Na mesma captura, o rótulo do orçamento estava cortado e o seletor de dias da retenção ficava fora da área visível no painel estreito. Registros `tmp/fase05-candidate-f05.2/linux-x64-budget-window.log` e `linux-x64-budget-f05.2.png`, com o PNG inspecionado.

### Layout do painel estreito

Em 17/11/2026, no checkout `1810888` com alterações locais, o teste Headless reproduziu o corte a 320 unidades em português, inglês, espanhol e chinês simplificado. Em português, o rótulo do orçamento precisava de aproximadamente 122 unidades em um espaço de 86, e o seletor de retenção terminava 139 unidades depois do limite horizontal do compositor. O orçamento e o prazo de retenção passaram a ter linhas próprias com rótulos que admitem quebra de texto. Os seletores cabem na área útil e o compositor conserva a rolagem vertical local.

A repetição passou com 33 testes focais. A matriz gerou 72 PNGs em 320, 380 e 560 unidades, escalas de 100%, 150% e 200%, temas claro e escuro e os quatro idiomas. Foram inspecionadas amostras de 320 unidades em português e chinês simplificado a 100%, inglês a 150% e espanhol a 200%. A fixture também reduziu a altura para 620, levou o seletor de dias à área visível e verificou que selecionar `30` atualiza a preferência. Artefatos em `tmp/fase05-desktop/reasoning-layout-before/` e `reasoning-layout-final/`.

No Windows x64 nativo, a janela de teste 960×620 em chinês simplificado expôs `1024` tokens e a seleção de `30` dias na UI Automation. No Ubuntu WSL 2/Xvfb, o single-file Linux x64 de diagnóstico `0.14.0-f05.layout.2` exibiu os rótulos e seletores completos na janela 1440×900 com o painel acoplado e encerrou normalmente. O processo executou o ELF com SHA-256 `2b6dd9da838ce291c0b074ccfd4553b432a8e178dc6cb62aafc35e29d57de4fa`. O PNG inspecionado, o inventário da fonte e o log estão em `tmp/fase05-desktop/reasoning-layout-linux/`. O desktop Linux nativo e a inclusão do ajuste de layout no próximo candidato de distribuição permanecem em aberto.

A correção entrou no [candidato local `0.14.0-f05.3`](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f053). A prova foi repetida com os assemblies do ZIP Windows x64 e com o ELF do tarball Linux x64 em WSL/Xvfb.

### Clipboard e seletor CSV no Windows nativo

Em 17/11/2026, no Windows x64 build 26300, o host gráfico Debug da [jornada anterior](task-02-jornadas-e-bson.md#consulta-edição-e-exportação-no-windows-nativo) abriu uma nova base LiteDB sintética. O MongoDB Community 8.0.34 standalone rodou em Podman/WSL com porta em loopback. A consulta foi acionada pela janela do Studio e trouxe dois documentos.

**Copiar JSON** copiou o primeiro documento selecionado. Em outra aba, sem conexão, `Ctrl+A` e `Ctrl+V` colaram o valor do clipboard do Windows. A UI Automation confirmou apenas o documento selecionado, com o `Int64` `9007199254740993`, o UUID formatado e o texto literal `=1+1`. A aba de destino ficou sem execução.

De volta à aba de origem, **Exportar página…** abriu o seletor nativo. Trocar o tipo para **CSV · proteção de fórmulas** também trocou a extensão sugerida para `.csv`. O Studio informou dois documentos exportados. A leitura do arquivo confirmou o apóstrofo antes de `=1+1`, os escapes de vírgula e aspas em `Ação, "B"`, os valores `Int64` e os bytes dos UUIDs preservados nesta amostra. A releitura via mongosh confirmou que os documentos de origem mantiveram os valores literais.

O mesmo ensaio executou uma consulta limitada com projeção via `F5`. O resultado apresentou só `_id` e `state`. Em **Documentos → Editar…**, a ação explícita releu pelo `_id` e abriu o modal com os campos completos, incluindo os omitidos pela projeção. O modal foi fechado sem gravar. O MongoDB confirmou os dois documentos intactos.

Artefatos em `tmp/fase05-desktop/mongo-c5b7f2e3/`. `clipboard-uia.txt` registra o campo após a colagem, `projecao-uia.txt` registra o modal e `comparacao-csv.json` registra a comparação com `mongo-readback.json`. O CSV tem SHA-256 `85B30FE29DD6E11821BBE8822AEA0E3EEB0F35AED21798D0AF1449889ABD4F40`. A janela foi fechada e o contêiner removido. A rodada usou automação de teclado na janela nativa. Teclado físico, IME, leitor de tela, clipboard Linux nativo e repetição com o executável final permanecem abertos.

### Envio pelo painel Copilot no Windows nativo

Em 17/11/2026, a janela Avalonia abriu com um HWND no Windows x64 build 26300. O harness Release carregou os assemblies do ZIP `0.14.0-f05.3`, incluindo os binários nativos de renderização e SQLite extraídos do single-file. O SHA-256 do ZIP é `753A57D3C276E526EDA4F2D106FEF53DBDE1F43D0B5A12F6C9F61EA798A3C317`. A conta já autenticada foi usada pela CLI oficial `1.0.99-2` e pelo SDK `1.0.14`.

A sonda abriu o painel pelo botão, selecionou o Copilot na lista e confirmou `auto` como único modelo elegível. A fixture LiteDB habilitou o envio de um prompt sintético com histórico desativado, sem workspace, ferramentas, anexos ou contexto do editor. O campo de composição recebeu foco e o botão **Enviar** aceitou o turno. A resposta **OK** apareceu no histórico visível, o painel mostrou **Concluído** e nenhuma chamada de ferramenta foi registrada. A janela encerrou com código zero.

O PNG de 1920×1200 foi renderizado da própria janela e inspecionado. Ele mostra o modelo, o foco no campo de composição, a resposta, o aviso de histórico desativado e a ação **Voltar ao editor**. O registro em `tmp/fase05-candidate-f05.3/` inclui `copilot-gui-native.log`, `copilot-gui-hashes.log`, `copilot-gui-proof.cs` e `copilot-gui-native.png`, cujo SHA-256 é `71533E998F5A24B79D70EFDC24BA45449E44660E0195F1A9FCEFB68C8F4E828B`. Os botões foram acionados pelos peers de automação. Seguem pendentes a jornada via inicialização do executável distribuído, Linux nativo, teclado físico, IME e leitor de tela.

### Texto e seleção no cliente Windows UI Automation

Em 17/11/2026, no Windows x64 build 26300, um cliente externo `System.Windows.Automation` inspecionou uma janela sintética montada com os assemblies do ZIP `0.14.0-f05.3`. A fixture carregou três linhas nos controles, com a segunda selecionada. A janela continha o `MongoTextEditor` editável, outro somente leitura e um `TextBox` padrão do Avalonia. Uma segunda janela com `TextBox` WPF serviu de controle positivo para o mesmo cliente.

| Controle | Resultado observado |
| --- | --- |
| Editor de script | Nome, foco e valor integral disponíveis. `ValuePattern` informou `IsReadOnly=False`. `TextPattern` ausente no editor e em seus descendentes. |
| Resultado somente leitura | Nome e valor integral disponíveis. `ValuePattern` informou `IsReadOnly=True`. `TextPattern` ausente no controle e em seus descendentes. |
| `TextBox` Avalonia | Valor integral disponível por `ValuePattern`. `TextPattern` ausente no controle e em seus descendentes. |
| `TextBox` WPF | `GetSelection` recuperou a segunda linha. A expansão a partir de um ponto dentro dela com `TextUnit.Line` recuperou a linha esperada. |

O peer do editor e o peer padrão usam `IValueProvider`. A ponte Win32 do Avalonia 12.1.2 mapeia `ValuePattern` e deixa `TextPattern` sem provedor no caminho de peers dos controles. A ausência de `TextPattern` impede obter a seleção e navegar por linha por essa API. O anúncio efetivo do leitor de tela permanece pendente. [Mapeamento Win32 do Avalonia 12.1.2](https://github.com/AvaloniaUI/Avalonia/blob/12.1.2/src/Windows/Avalonia.Win32.Automation/AutomationNode.cs#L83-L98) · [Contrato TextPattern do Windows](https://learn.microsoft.com/en-us/dotnet/framework/ui-automation/ui-automation-textpattern-overview)

Em `tmp/fase05-candidate-f05.3/`, `editor-uia-native.log` registra a rodada final e `editor-uia-assembly-contract.log` guarda os hashes e as interfaces lidas dos assemblies. A fixture e o cliente estão em `editor-uia-proof/`.

### Resultado de importação e revisão de interrupção

Em 17/11/2026, a [jornada de pacote lógico](task-02-jornadas-e-bson.md#pacote-lógico-e-restauração-de-definições-no-windows) exibiu **Revisar importação interrompida** sobre o texto de resultado no Windows x64. A causa foi o compartilhamento da mesma linha da grade pelos dois controles. A revisão passou a ocupar uma linha própria, abaixo da importação avulsa.

A asserção de geometria do teste de renderização confirmou a falha antes da mudança. Depois da correção, passaram os três testes focados de Explorer, Ferramentas e renderização localizada. A conferência da área rolada em Headless, em pt-BR nos temas claro e escuro, mostrou o estado de erro da importação avulsa e a revisão expandida sem interseção. As capturas dessa seção são de 1100×740 a 100%.

A jornada foi repetida no Windows x64 na janela nativa, em pt-BR no tema escuro e a 150%, com MongoDB Community 8.0.34 em loopback. A sonda carregou as bibliotecas extraídas do ZIP `0.14.0-f05.4` com a DLL Desktop da build Release corrigida. Foram confirmadas a recusa do pacote alterado, a restauração do original e a legibilidade do resultado na captura de 1650×1110. A matriz de tamanhos, escalas e idiomas da seção Transferir permanece parcial.

Em `tmp/fase05-candidate-f05.4/`, `package-restored.png` mostra a sobreposição anterior. `transfer-layout-before.log` e `transfer-layout-after.log` registram a regressão. `transfer-layout-headless/` contém os PNGs claro e escuro. `transfer-layout-native/` contém as capturas da janela corrigida, o resultado da jornada e os hashes das DLLs e dos PNGs.

Na repetição com o [candidato local 0.14.0-f05.5](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f055), todas as DLLs usadas pela janela vieram do novo ZIP Windows x64. A importação recusou a alteração após a prévia e restaurou o pacote íntegro. A captura final, em pt-BR no tema escuro a 150%, mostra o resultado sem sobreposição. Em `tmp/fase05-candidate-f05.5/`, `mongo-gui-package.log` guarda o resultado e `mongo-gui-package-hashes.log` guarda a origem das bibliotecas. `package-restored.png` tem SHA-256 `30F3359E1C0AAB016C28E8EE2FAD8C029766790C2780260BA66385EB937C08C8`. O ensaio abriu a janela por uma sonda com workspace isolado. A abertura com o executável distribuído em perfil Windows descartável segue pendente.

A [prova do seletor nativo de pasta](task-02-jornadas-e-bson.md#seletor-nativo-de-pasta-para-pacote-lógico) com a mesma candidata confirmou propriedade do diálogo, retorno à janela após cancelar e seleção de um caminho Unicode seguida de confirmação explícita no Studio.

O [seletor nativo de arquivo da importação avulsa](task-02-jornadas-e-bson.md#seletor-nativo-de-arquivo-para-importação-avulsa) confirmou, para os três formatos, que a escolha de um caminho Unicode retorna à janela **Ferramentas** e que cancelar preserva o formulário e a confirmação já digitada.

### Nome acessível dos perfis em Conexões

Em 17/11/2026, durante o [teste de desbloqueio pelo Studio Linux x64](task-02-jornadas-e-bson.md#teste-da-conexão-pelo-studio-linux-x64), uma consulta ao barramento AT-SPI observou que o item selecionável da janela Conexões no candidato `0.14.0-f05.6` usava a representação textual interna do perfil como nome acessível. A árvore incluía a URI sem senha e a referência opaca do cofre. O esperado era o nome exibido na lista. [Interface Accessible do AT-SPI](https://gnome.pages.gitlab.gnome.org/at-spi2-core/libatspi/class.Accessible.html)

A correção vinculou o nome acessível dos itens da lista ao nome do perfil. O teste Headless de regressão falhou com 586 caracteres no nome sintético antes da correção e passou após a mudança. Os oito testes de `LocalizationUiTests` passaram em Release. As capturas Headless da janela vazia em pt-BR/claro e zh-CN/escuro foram inspecionadas.

A repetição com o single-file Linux x64 `0.14.0-f05.6-atspi-proof`, SHA-256 `02DF4CF9BEF9F78A807CF0F111846A731849025C554FF3E125F1DD463ED8EF32`, confirmou `list item: F05 reader` no barramento antes e após autenticar no MongoDB. Na mesma sessão, cancelar e repetir o teste de conexão continuou funcionando. O PNG da lista preenchida foi inspecionado em pt-BR/claro. Em `tmp/fase05-candidate-f05.6/linux-keyring-studio-proof/`, `automation-name-before.log` e `automation-name-after.log` guardam a regressão. A pasta `fixed/` guarda o hash, a árvore AT-SPI, o PNG e o log da compilação de prova.

Os [portáteis f05.8](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f058) repetiram a asserção do nome acessível pelo AT-SPI no Linux x64 e ARM64 com Xvfb, com QEMU no ARM64. A validação com leitor de tela em desktop nativo segue pendente.

Em Xvfb, a [jornada do Console Linux](task-02-jornadas-e-bson.md#console-e-clipboard-pelo-portátil-linux) também confirmou o foco do editor após `F6`, a colagem de uma consulta por `Ctrl+V`, a leitura do resultado pelo AT-SPI e o uso do clipboard X11 e do seletor GTK com o executável empacotado.

### Orca e foco no Explorer Linux x64

Em 17/11/2026, o portátil `0.14.0-f05.8` Linux x64, SHA-256 `B258175378F8D6A8D30436F176F0B59A2F4DCD1CC785B403A79CC108108C7290`, abriu no Ubuntu 24.04 em contêiner no WSL 2 com Xvfb. O ensaio usou MongoDB 8.0.34 descartável com SCRAM-SHA-256, painel em pt-BR e Orca 46.1 com Speech Dispatcher 0.12.0-rc2 e eSpeak NG. As teclas foram enviadas via X11. [Opções de execução do Orca](https://gnome.pages.gitlab.gnome.org/orca/help/introduction.html)

Com o Explorer preenchido, o primeiro `F6` moveu o foco para **Editor de script ou consulta**. O Orca enviou esse nome e o comentário inicial do Console ao sintetizador. O segundo `F6` focou a linha visual **F05 reader · conectada**, cujo nome no AT-SPI e anúncio correspondente eram `TreeViewItem`. `Tab` focou **Detalhes do item** e `Shift+Tab` voltou à linha com o mesmo nome genérico. O esperado era que o nome acessível da linha seguisse seu rótulo visível.

Os resultados do portátil estão em `tmp/fase05-candidate-f05.8/linux-orca-studio-x64/`. O log `studio-orca.log` guarda a sequência de focos e `orca-events.log` registra as mensagens enviadas ao sintetizador. A captura `announcements.wav` contém sinal de áudio PCM estéreo de 44,1 kHz capturado no monitor do PulseAudio. A inspeção de `orca-explorer.png` confirmou o contorno de foco e o rótulo visível da linha.

A correção vinculou o nome acessível de cada linha da árvore de conexões ao mesmo rótulo exibido. A regressão Headless acionou `F6` a partir do editor e confirmou o nome da linha selecionada, o foco e a seleção. Antes, o peer do Avalonia retornou um nome vazio. Depois, retornou **Desenvolvimento · Loja · conectada**. Os quatro testes de `WorkspaceRenderingTests` e `DatabaseExplorerUiTests` passaram em Release. As amostras do workspace em pt-BR a 960×620 nos temas claro e escuro foram inspecionadas. Os registros estão em `tmp/fase05-orca-explorer/before.log`, `after.log` e `headless/`.

O single-file de prova `0.14.0-f05.8-orca-proof`, com SHA-256 `F0054FDB5E5473CEEFBB172FB5476CD0B0CDBCD38914F0629F9CAA123CD08EF4`, repetiu o percurso no mesmo ambiente. O AT-SPI expôs **F05 reader · conectada** e **f05keyring** nas respectivas linhas da árvore. O Orca anunciou **F05 reader · conectada** no segundo `F6` e ao retornar com `Shift+Tab`. O nome e o comentário do editor continuaram disponíveis no primeiro `F6`. Os PNGs do editor e do Explorer têm os mesmos hashes nas duas rodadas. A comparação de foco, falas e hashes está em `tmp/fase05-orca-explorer/comparacao-orca.log`. As capturas e os logs da repetição estão em `fixed/`, e os contêineres e a rede foram removidos.

O [candidato local f05.9](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f059) repetiu a prova no executável original do tarball Linux x64, com o SHA-256 do pacote verificado dentro do contêiner. O percurso `F6`, `F6`, `Tab` e `Shift+Tab` manteve os nomes e a ordem de foco esperados. O Orca repetiu o nome **F05 reader · conectada** nas duas chegadas ao Explorer, e os PNGs do editor e do Explorer coincidiram por SHA-256 com as capturas do f05.8. Os dados de foco, fala e capturas estão em `tmp/fase05-candidate-f05.9/linux-orca-studio-x64/` e `tmp/fase05-candidate-f05.9/orca-retest.log`.

No tarball ARM64 f05.9, sob QEMU em Xvfb, o AT-SPI também confirmou os nomes da linha de conexão e do banco e os dois focos após `F6`. O GCR emitiu avisos ATK/GLib no diálogo de desbloqueio. O ensaio confirmou o erro após cancelamento, autenticou na repetição e terminou com código zero. O log e o PNG do foco estão em `tmp/fase05-candidate-f05.9/linux-keyring-studio-arm64/`. A fala do Orca nesta rodada foi exercitada no x64.

O DEB x64 f05.9 também passou com Orca em Ubuntu 24.04 no WSL 2 com Xvfb. O ensaio verificou o SHA-256 do DEB `d7cee877844bf8811d20bb759a00213c21669f3984f483a3e10374ca01cc6da4`, instalou a versão `0.14.0~f05.9` com `dpkg` e confirmou o marcador `apt` e o hash do executável instalado contra o publish. Após autenticar no MongoDB descartável, repetiu o mesmo percurso de foco e os mesmos anúncios do portátil. Os logs, PNGs e áudio estão em `tmp/fase05-candidate-f05.9/linux-orca-deb-x64/`.

O ensaio comprova a interação do Orca com o Studio em X11 isolado. A homologação F05-E04 ainda exige o desktop Linux nativo, o leitor de tela Windows, o teclado físico e os layouts e IME aplicáveis.

### Orca no resultado de importação do f05.10

Em 17/11/2026, o [tarball Linux x64 f05.10](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0510) repetiu a [recusa por SHA-256](task-02-jornadas-e-bson.md#repetição-no-candidato-f0510) no Ubuntu 24.04 em WSL 2 com Xvfb. A sonda usou Orca 46.1, AT-SPI 2.52, Speech Dispatcher 0.12.0-rc2 e eSpeak NG. Depois da recusa, a sonda focou por clique o campo somente leitura e usou as teclas de navegação de texto. O AT-SPI expôs o estado e o Orca enviou **Falha na validação da origem** e os contadores ao sintetizador. O nome anunciado antes do texto foi o genérico `TextBox`. A prova cobre a leitura sob foco. O anúncio automático da recusa e a navegação somente por teclado seguem sem prova nesse cenário.

O áudio PCM estéreo de 44.100 Hz teve 380.663 quadros e amostras não nulas. A captura inspecionada mostra o foco no campo e o motivo da recusa na barra de status. A sonda precisou encerrar manualmente o processo Orca descartável depois de gravar o áudio, pois ele permaneceu ativo após o sinal de término. O MongoDB continuou vazio após a recusa, e a reimportação do pacote íntegro passou. Os registros `orca-import-focus.txt`, `orca-import-utterance.txt`, `orca-import-result.wav`, `orca-import-result.png` e `run.log` estão em `tmp/fase05-candidate-f05.10/linux-package-progress-orca-x64-218be3a4/`. A validação em desktop Linux nativo continua aberta.

#### Nome acessível e chegada por Tab

O campo somente leitura passou a expor **Resultado da importação do pacote**, com nome localizado nos quatro idiomas. O teste de renderização verifica o nome em pt-BR, a propriedade somente leitura e a posição em relação às seções seguintes. Nove testes de renderização e localização passaram. As capturas do teste em claro e escuro foram inspecionadas e estão em `tmp/fase05-candidate-f05.10/import-a11y-headless/`. O log é `import-a11y-integration.log`.

Em 17/11/2026, a build diagnóstica Linux x64 `0.14.0-f05.10-a11y`, com SHA-256 do tarball `1B3039DCD3826ABB685DCADFF99CDC2EFA1BA3AE631334CD7B5CDFD525A1698D`, repetiu a recusa em WSL 2 com Xvfb. Na primeira tentativa, a sonda presumiu foco no botão de importação ao abrir o Orca após a recusa e parou nessa asserção. Na rodada aprovada, a sonda estabeleceu o foco no campo de confirmação do banco. O primeiro Tab focou **Importar no banco selecionado** e o segundo focou **Resultado da importação do pacote**. O Orca enviou ao sintetizador o nome específico, a indicação de somente leitura e **Falha na validação da origem** com os contadores.

O áudio PCM teve 504.976 quadros estéreo a 44.100 Hz e amostras não nulas. A captura inspecionada do foco tem SHA-256 `8C2007155342AFA7938C486B017CB568435661F7D5ADAE458360B5DD091CA2E3`. O verificador confirmou zero namespaces após a recusa e releu os dados após repetir a restauração com o pacote íntegro. Registros, captura e áudio em `tmp/fase05-candidate-f05.10/linux-package-progress-orca-named-x64-7179c271/`. O ensaio cobre a navegação a partir da confirmação em laboratório. A jornada integral pelo teclado, o anúncio automático e a validação em desktop nativo permanecem abertos.

O [portátil Linux x64 f05.11](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0511) repetiu a validação em Ubuntu 24.04 no WSL 2 com Xvfb, Orca 46.1 e MongoDB Community 8.0.34 descartável com SCRAM-SHA-256. Após alterar um byte do Extended JSON depois da prévia, o Studio recusou a importação. A partir do campo de confirmação, dois toques em Tab levaram o foco ao resultado, passando pelo botão de importação. O Orca enviou ao sintetizador **Resultado da importação do pacote**, a indicação de somente leitura, **Falha na validação da origem** e os contadores. A captura inspecionada mostra o contorno de foco e o erro de SHA-256 na barra de status. O áudio PCM contém 514.794 quadros estéreo a 44.100 Hz com sinal não nulo.

O banco continuou vazio após a recusa. Na repetição com o pacote íntegro, a leitura independente confirmou os tipos BSON, o índice secundário, a view com projeção e o validador. Os registros `run.log`, `orca-import-utterance.txt`, `orca-import-result.png`, `orca-import-result.wav` e `readback.json` estão em `tmp/fase05-candidate-f05.11/linux-package-progress-orca-named-x64-e15962c9/`. O anúncio automático da recusa, o percurso integral por teclado e a prova em desktop nativo seguem em aberto.

Na primeira rodada f05.11 ARM64 sob QEMU, o AT-SPI confirmou o botão após o primeiro Tab e o nome e conteúdo do campo após o segundo. O log do Orca registrou as teclas, mas a asserção de fala expirou sem encontrar o anúncio esperado. A rodada parou antes da restauração do pacote íntegro. Registros `run.log`, `orca-import-focus.txt` e `orca-speech.log` em `tmp/fase05-candidate-f05.11/linux-package-progress-orca-named-arm64-9aff4ad1/`.

Na repetição ARM64 com pausas entre os eventos de foco, o Orca anunciou o nome do campo, a indicação de somente leitura e a falha cerca de 2,6 segundos após registrar o segundo Tab, antes da navegação no texto. A captura inspecionada mostra o foco e a mensagem de SHA-256. O PCM tem 1.933.062 quadros estéreo a 44.100 Hz e sinal não nulo. O MongoDB continuou vazio após a recusa, e a restauração íntegra confirmou BSON, índice, view e validador com saída zero. Os registros estão em `tmp/fase05-candidate-f05.11/linux-package-progress-orca-named-arm64-29deacc4/`. O resultado foi obtido sob QEMU, com WSL 2 e Xvfb.

#### Foco e falha de importação no Windows x64 f05.11

Em 17/11/2026, uma sonda abriu a janela Ferramentas em Windows x64 build 26300, pt-BR e tema escuro, com workspace sintético em diretório próprio. Os dez assemblies do produto usados pela sonda foram extraídos do [ZIP Windows x64 auditado](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0511) e conferidos por SHA-256. O MongoDB Community 8.0.34 descartável foi publicado somente em loopback.

A sonda alterou o Extended JSON após a prévia e conferiu a recusa por SHA-256, o estado **Falha na validação da origem** e zero coleções no destino. A partir do campo de confirmação, o primeiro Tab focou **Importar no banco selecionado** e o segundo focou **Resultado da importação do pacote**. O cliente Windows UI Automation retornou o nome e o valor do campo com o estado e os contadores da recusa. A captura da janela mostra o contorno de foco e a mensagem de SHA-256 na barra de status.

Com o pacote íntegro, a restauração terminou com código zero. A releitura confirmou o BSON original, o índice `qty_1`, a view com projeção e o validador que recusou tipo inválido com código 121. A sonda também confirmou zero checkpoints pendentes. Registros `mongo-gui-package.log`, `mongo-gui-package-hashes.log`, `windows-import-uia-focus.txt`, captura da janela `windows-import-uia-focused.jpg` e renderizações `windows-import-render.png` e `windows-import-restored.png` em `tmp/fase05-candidate-f05.11/`. O leitor de tela Windows, o teclado físico, o percurso integral pela interface e o executável distribuído em perfil descartável seguem pendentes.

Em 17/11/2026, o responsável adiou a homologação com o Narrador do Windows. O critério de leitor de tela Windows permanece aberto na F05-E04.

#### Resultado da validação do pacote no f05.15

Em 17/11/2026, o pacote Linux x64 f05.15 repetiu a divergência de SHA-256 em Ubuntu 24.04 com WSL 2 e Xvfb. Do campo de confirmação, dois Tabs levaram ao resultado passando pelo botão de importação. O Orca 46.1 enviou ao sintetizador o nome **Resultado da importação do pacote**, a indicação de somente leitura e **Falha na validação da origem** com zero inserções e modificações. A captura inspecionada mostrou o foco e o diagnóstico. O PCM gravado tem 1.188.525 quadros estéreo a 44.100 Hz e sinal não nulo. Logs, captura e áudio em `tmp/fase05-candidate-f05.15/linux-package-progress-orca-named-x64-b4f605c6/`.

Na janela Win32 com os assemblies do ZIP Windows x64 f05.15, o cliente Windows UI Automation confirmou o nome do mesmo campo e os contadores ao ler o valor. Registro `tmp/fase05-candidate-f05.15/windows-package-validation-uia.txt`. Teclado físico e desktops nativos permanecem em aberto. A homologação com o Narrador segue adiada. [Recusa e restauração do pacote no f05.15](task-02-jornadas-e-bson.md#pacote-lógico-no-f0515)

### Atalho padrão do autocomplete CPU com ABNT2 no f05.12

Em 17/11/2026, duas janelas Win32 com os assemblies do ZIP Windows x64 f05.12 e workspaces LiteDB sintéticos exercitaram o Nano INT4 e o Small INT8 CPU. O layout ativo `0xF0100416` mapeou os scan codes `0x35` e `0x27` para ponto e vírgula e cedilha. A sonda aguardou a ativação da janela e confirmou o foco do editor antes de enviar os scan codes por `SendInput`.

Com o atalho padrão, `Ctrl+Ç` manteve a prévia fechada e o rascunho intacto. `Ctrl+;` exibiu `is` na prévia sem alterar `$exts`. Tab confirmou `$exists`, `Ctrl+Z` restaurou exatamente `$exts` e Escape descartou a segunda prévia sem mudar o rascunho. Ambos os processos terminaram com código zero. Os módulos ONNX carregados tiveram os hashes do ZIP auditado.

As capturas inspecionadas dos pixels da janela em primeiro plano mostram a prévia dentro do painel e a inserção no editor após Tab, com 1650×1110 pixels a 150%. Registros `windows-cpu-editor-nano-f3e18881.log`, `windows-cpu-editor-small-72431e44.log` e capturas em `windows-default-key-nano-f3e18881/` e `windows-default-key-small-72431e44/`, em `tmp/fase05-candidate-f05.12/`. A prova cobre o caminho nativo de eventos de teclado em ABNT2 por automação. Digitação física, outras combinações de layout e IME e execução do pacote em perfil descartável permanecem abertas. [Resultados dos corpora](task-05-correcoes-e-consolidacao.md#autocomplete-cpu-com-os-portáteis-f0512)

### Regressão de entrada do editor no f05.12

Em 17/11/2026, o VSTest do snapshot f05.12 executou `AiCompletionUiTests`, `TraditionalCompletionUiTests` e `EditorKeyBindingsSessionTests`. Os 63 testes passaram, incluindo abertura por caractere disparador, navegação de placeholders com Tab e Shift+Tab e persistência de atalhos personalizados. O resumo está em `tmp/fase05-candidate-f05.12/editor-input-release.log`. A cobertura é automatizada e complementa as jornadas de teclado, layout e IME da F05-E04.

### Composição IBus no portátil Linux x64 f05.12

Em 17/11/2026, o portátil Linux x64 f05.12 foi executado em Ubuntu 24.04.5 com WSL 2, Xvfb, Openbox, IBus 1.5.29 e LibPinyin 1.15.7. O SHA-256 do tarball conferido antes da execução é `68C0E40B0BEA61E7988A04C1A9ADCD249E8128DA8BDFDE3D1A85EAEA2E6F72DC`. A sonda envia as teclas X11 de `nihao` e verifica, via AT-SPI, se o rascunho permanece `//` durante a composição e depois de Escape. Em seguida, repete a composição e seleciona a primeira sugestão, com o resultado esperado `//你好`.

Nas duas primeiras rodadas, a seleção do LibPinyin falhou no comando `ibus engine`. Com um socket explícito e seleção via D-Bus, o motor tornou-se ativo. O portal `org.freedesktop.portal.IBus` ainda falhou ao iniciar com `Not connected to the ibus bus`. Nesse cenário, o Studio recebeu `//nihao` como texto literal e a sonda parou na primeira asserção. A captura inspecionada `preedit.png` e os logs `run.log` e `ibus.log` estão em `tmp/fase05-candidate-f05.12/ibus-proof-x64-35f17732/`. O [backend IBus do Avalonia 12.1.2](https://raw.githubusercontent.com/AvaloniaUI/Avalonia/12.1.2/src/Avalonia.FreeDesktop/DBusIme/IBus/IBusX11TextInputMethod.cs) cria o contexto de entrada por esse portal.

Na repetição, a sonda propagou `IBUS_ADDRESS`, `DISPLAY` e os caminhos XDG ao ambiente de ativação da sessão D-Bus. O portal iniciou e respondeu à verificação antes da abertura do Studio. O AT-SPI confirmou `//` durante a composição e após Escape. Na segunda composição, a tecla `1` confirmou `//你好`, e o Studio encerrou com código zero. A correção foi aplicada à configuração do laboratório.

O registro `run.log`, a releitura `committed.txt` e as capturas estão em `tmp/fase05-candidate-f05.12/ibus-proof-x64-d3ea4bcf/`. A inspeção de `candidate-before-selection.png` confirmou a lista de alternativas com **你好** na primeira posição e o rascunho ainda em `//`. A lista apareceu no canto superior esquerdo no Xvfb. `committed.png` mostra o texto confirmado no editor. A prova cobre composição, cancelamento e confirmação no X11 de laboratório. O posicionamento da lista ficou para a repetição abaixo.

#### Atualização da posição do cursor para o IBus

Em 17/11/2026, a sonda repetiu a sequência do LibPinyin com o ponto de inserção deslocado ao fim da quarta linha. O portátil f05.12 registrou apenas dois `SetCursorLocation`, com os retângulos `(1, 20, 0, 0)` e `(339, 203, 1, 21)` durante o foco inicial. O IBus abriu a lista no canto superior esquerdo. O rascunho ficou intacto até a confirmação de `你好` e o Studio encerrou com código zero. Registros e captura inspecionada em `tmp/fase05-ime-cursor/ibus-proof-x64-464b7a7f/`.

O adaptador do editor delegava a leitura do retângulo e descartava a notificação de mudança de posição. Ele passou a encaminhar as seis notificações do cliente de entrada do AvaloniaEdit e a remover as inscrições quando o cliente é substituído. A regressão automatizada observou zero das seis notificações na base f05.12. Após recompilar com a correção, os dois testes do cliente de IME passaram, incluindo o descarte das notificações do cliente substituído. A suíte UnitTests Release teve 3.838 aprovados e 20 ignorados. Os registros são `before.log`, `after.log` e `unit-release.log` em `tmp/fase05-ime-cursor/`. [Cliente de entrada do Avalonia](https://raw.githubusercontent.com/AvaloniaUI/Avalonia/12.1.2/src/Avalonia.Base/Input/TextInput/TextInputMethodClient.cs) · [Notificações de cursor no AvaloniaEdit](https://raw.githubusercontent.com/AvaloniaUI/AvaloniaEdit/12.0.0/src/AvaloniaEdit/Editing/TextArea.cs#L1182-L1207)

Na comparação com a build diagnóstica Linux x64 baseada no f05.12 e com a correção, o D-Bus registrou `(625, 266, 2, 21)` ao levar o cursor para a quarta linha e `(653, 266, 2, 21)` ao confirmar o texto. A lista apareceu abaixo do ponto de inserção na captura inspecionada. Escape preservou o rascunho, a tecla `1` confirmou `你好` e o Studio encerrou com código zero. O primeiro tarball diagnóstico foi reempacotado com permissão de execução Unix. O SHA-256 do tarball usado na prova é `B29451E0A4E8AB54BA592AD3FF67C55BE8465ECB9CBE4F530992A3C23F44DE44`.

O registro `run.log`, os retângulos de `cursor.log` e as capturas `candidate-before-selection.png` e `committed.png` estão em `tmp/fase05-ime-cursor/ibus-proof-x64-804a4a9e/`. Os mesmos 63 testes de integração de atalhos e autocomplete passaram com a correção, conforme `tmp/fase05-ime-cursor/editor-integration.log`. A interação com a lista do Studio foi verificada na rodada abaixo.

#### Composição com sugestões do Studio abertas

Em 17/11/2026, a build diagnóstica Linux x64 com a correção de posição repetiu o LibPinyin em WSL 2 e Xvfb. A sonda digitou `db.`, abriu a lista contextual por Ctrl+Espaço, confirmou `getCollection` pelo AT-SPI e iniciou a composição de `nihao`. Duas composições mantiveram a lista do Studio visível, sob a lista de candidatos do IBus, como mostram as capturas inspecionadas. Escape manteve `db.`. Depois da seleção da primeira alternativa, o AT-SPI leu `db.你好` e a lista do Studio mostrou que nenhuma sugestão correspondia ao texto. O processo encerrou com código zero. Logs, árvores e PNGs em `tmp/fase05-ime-autocomplete/ibus-proof-x64-d849adc8/`.

O cliente de entrada do AvaloniaEdit 12.0.0 reporta `SupportsPreedit = false`. No backend IBus, essa capacidade controla o envio de atualizações de composição ao editor. A lista do Studio dependia desse evento para se fechar ao iniciar a composição. [Cliente de entrada do AvaloniaEdit](https://raw.githubusercontent.com/AvaloniaUI/AvaloniaEdit/12.0.0/src/AvaloniaEdit/Editing/TextArea.cs#L1142-L1145) · [Backend IBus do Avalonia](https://raw.githubusercontent.com/AvaloniaUI/Avalonia/12.1.2/src/Avalonia.FreeDesktop/DBusIme/IBus/IBusX11TextInputMethod.cs#L50-L74)

O adaptador do Studio passou a oferecer composição no editor editável quando o TextArea delega a renderização. Uma camada de desenho mostra o texto sublinhado e o cursor da composição usando as métricas do editor. O documento continua com o conteúdo confirmado. O início da composição aciona o fechamento da lista e do ghost pelo caminho já usado no Studio. A camada também é limpa quando o editor perde o foco ou sai da árvore visual.

Na build diagnóstica Linux x64 corrigida, com SHA-256 `7667F39065B0688FD88E80DE756DFA36EF2A874E7779133C3AC446D77FCFD39C`, o AT-SPI encontrou `getCollection` antes da composição e a lista do Studio deixou de aparecer nas duas composições. A captura `ime-first.png` mostra o preedit sublinhado e a lista nativa junto ao cursor. `ime-canceled.png` mostra o rascunho original. `ime-committed.png` mostra a confirmação de `你好`. O AT-SPI leu `db.` durante a composição e após Escape, e `db.你好` após a confirmação. O Studio encerrou com código zero. Logs, árvores e capturas em `tmp/fase05-ime-autocomplete/ibus-proof-x64-a7c5e9b0/`.

Os três testes focais de IME passaram. O teste com o TextArea real verifica a capacidade de composição, a estabilidade do documento e do cursor e a restrição a editores editáveis. A suíte UnitTests Release teve 3.839 aprovados e 20 ignorados. Passaram 65 testes de integração de autocomplete, atalhos e renderização. Os registros são `compile-ime.log`, `unit-release.log` e `editor-integration.log` em `tmp/fase05-ime-autocomplete/`. IME com lista tradicional foi exercitado em Ubuntu 24.04.5 x64 e Xvfb no WSL 2.

#### Composição com prévia de IA local aberta

Em 17/11/2026, a mesma build diagnóstica Linux x64 rodou em tema escuro no laboratório Ubuntu 24.04.5 com WSL 2 e Xvfb. A sonda conferiu o manifesto e os hashes e tamanhos dos 14 arquivos do Nano INT4 montado somente para leitura. O modelo usou CPU, 4.096 tokens de contexto, até 64 de complemento e prefix cache desabilitado. Os SHA-256 das bibliotecas ONNX Runtime e GenAI mapeadas no processo coincidiram com os registrados para o portátil f05.12.

Com o cursor entre `$ex` e `ts`, Ctrl+; mostrou a prévia `is`. O AT-SPI leu o rascunho original antes e durante a composição. Iniciar LibPinyin fechou a prévia de IA. Escape descartou a primeira composição com o rascunho intacto. Na segunda, selecionar a primeira alternativa produziu exatamente `db.items.find({ archivedAt: { $ex你好ts: false } })`. A prévia ficou fechada após Escape e após a confirmação. O Studio encerrou com código zero.

As duas primeiras rodadas foram interrompidas por seletores da sonda para a prévia. A rodada aprovada usou o rótulo de status e confirmou `is` na árvore visível. Logs, hashes, árvores e quatro PNGs inspecionados estão em `tmp/fase05-ime-cpu/ibus-proof-x64-0e2d5483/`. A captura da composição no meio do texto mostra que o sublinhado cobre parte do sufixo enquanto o IME está ativo. A releitura confirmou a preservação do sufixo após cancelar e confirmar. A composição com o Small INT8 ficou para a rodada abaixo.

#### IBus com os dois modelos CPU no portátil f05.13

Em 17/11/2026, a prova foi repetida com o executável do tarball Linux x64 f05.13, conferido por SHA-256 `7AFC3ECB55D23578A5107844F1B7348641CFAFDD81037E31F33632784950C747`. Os dois processos usaram Ubuntu 24.04.5, WSL 2, Xvfb e LibPinyin 1.15.7 em perfis descartáveis separados. Os manifestos e 14 arquivos de cada variante foram verificados antes da execução. O Nano INT4 usou 4.096/64 tokens de contexto/saída e o Small INT8 usou 8.192/128, ambos com prefix cache desabilitado. Os módulos ONNX Runtime e GenAI mapeados pelos dois processos tiveram os hashes registrados para o portátil Linux x64.

O atalho `Ctrl+;` exibiu `is` nos dois modelos. Iniciar a composição fechou a prévia. O AT-SPI confirmou o rascunho original durante a composição e após Escape. Na repetição, selecionar a primeira alternativa inseriu `你好` exatamente entre `$ex` e `ts`, com a prévia ainda fechada. Os dois processos encerraram com código zero. Os PNGs inspecionados confirmaram a prévia, a lista nativa junto ao cursor e a inserção. A camada de composição cobre visualmente parte do sufixo durante a digitação, com o conteúdo preservado.

Os logs, as árvores AT-SPI, os hashes das bibliotecas e as capturas estão em `tmp/fase05-candidate-f05.13/ime-cpu/ibus-cpu-nano-ec082db7/` e `tmp/fase05-candidate-f05.13/ime-cpu/ibus-cpu-small-29862f16/`. A prova cobre IBus no portátil Linux x64 em laboratório. Os demais IMEs, o teclado físico e os desktops nativos seguem pendentes.

### Autocomplete CPU no editor do f05.15

Em 17/11/2026, a janela Win32 com os assemblies do ZIP Windows x64 f05.15 usou um workspace sintético, layout compatível com ABNT2 e os modelos Nano INT4 e Small INT8. Os manifestos e os 14 arquivos de cada pacote foram conferidos. A sonda confirmou que a tecla de `ç` com Ctrl não abriu a prévia e que `Ctrl+;` acionou a inferência CPU. Os módulos ONNX carregados coincidiram por SHA-256 com os extraídos do ZIP. Com o Nano, a prévia exibiu `is`, Tab completou `$exists`, `Ctrl+Z` restaurou o buffer original e Escape descartou a nova prévia. A primeira tentativa parou por falta do coletor PNG no diretório da sonda. A repetição com o coletor terminou com código zero. Logs `windows-cpu-editor-nano-5a50f289.log` e `windows-cpu-editor-nano-78c1bc2e.log`, com capturas inspecionadas em `windows-cpu-editor-nano-78c1bc2e/`, sob `tmp/fase05-candidate-f05.15/`.

Com o Small, Escape cancelou a solicitação enquanto o editor exibia o estado de carregamento do modelo. O rascunho permaneceu intacto e a sonda observou 15,4 segundos sem prévia tardia. Uma nova solicitação exibiu `is`, Tab completou `$exists`, `Ctrl+Z` restaurou o rascunho e Escape fechou a prévia seguinte. A sonda encerrou com código zero. O log `windows-cpu-editor-small-c413cbb0.log` e as capturas em `windows-cpu-editor-small-c413cbb0/` estão sob `tmp/fase05-candidate-f05.15/`.

No executável do portátil Linux x64 f05.15, Nano e Small confirmaram a composição IBus com LibPinyin em WSL 2 e Xvfb. Iniciar a composição fechou a prévia `is`. Escape preservou o rascunho original. A escolha da primeira alternativa inseriu `你好` entre `$ex` e `ts` e manteve a prévia fechada. O AT-SPI releu o texto e ambos os processos encerraram com código zero. A captura do Small mostra que a composição cobre parte do sufixo enquanto está ativa. O sufixo reaparece completo após a inserção. Logs, árvores e capturas em `tmp/fase05-candidate-f05.15/ime-cpu/ibus-cpu-nano-39bd9cf0/` e `tmp/fase05-candidate-f05.15/ime-cpu/ibus-cpu-small-9b8ec017/`.

Seguem pendentes as provas com teclado físico, os demais IMEs, o ciclo em perfil Windows descartável e o desktop Linux nativo. A homologação com o Narrador do Windows fica adiada a pedido do responsável.

## Barra de rolagem na mensagem de disponibilidade do agente

Em 17/11/2026, a captura `tmp/fase05-candidate-f05.14/copilot-gui-f54c56ae/account.png` mostrou a barra vertical sobre o fim de uma linha da mensagem do Copilot. A captura foi feita com o portátil Linux x64 f05.14 em WSL 2 e Xvfb. Na reprodução Headless em Windows x64, a borda direita do texto estava em `658` e a barra começava em `642`, no mesmo sistema de coordenadas. O teste com a base anterior registrou 16 pixels lógicos de sobreposição em `tmp/fase05-agent-status/before.log`.

No mesmo portátil f05.14, a sonda AT-SPI em Ubuntu 24.04.5 e WSL 2 mediu a borda direita do texto em `1427` e a esquerda da barra em `1411`, com Xvfb configurado a 1440×1000. A diferença de 16 pixels coincide com a largura da barra. O log e a captura inspecionada estão em `tmp/fase05-candidate-f05.15/copilot-gui-76359951/`.

O tema Fluent sobrepõe a barra ao conteúdo quando o recolhimento automático está habilitado. O componente `StatusScroll` passou a desabilitar o recolhimento automático para reservar uma coluna própria à barra quando há rolagem vertical. [Template do Avalonia Fluent 12.1.2](https://raw.githubusercontent.com/AvaloniaUI/Avalonia/12.1.2/src/Avalonia.Themes.Fluent/Controls/ScrollViewer.xaml#L24-L69)

Passaram os 33 testes Release de `AgentChatHostUiTests`, `AgentChatUiTests` e `AgentCliAccountUiTests` na compilação diagnóstica corrigida. O teste de regressão forçou a rolagem da região de status em 48 combinações de pt-BR, en, es e zh-CN, temas claro e escuro, janelas de 960×620 e 1366×620 e escalas de 100%, 150% e 200%. A comparação admite um pixel físico de arredondamento nas bordas em escala fracionária. Foram inspecionados seis PNGs Skia, incluindo a coluna da barra com rolagem forçada em ambos os temas e o texto localizado em painel acoplado e em superfície própria. Resultados, amostras e hashes dos 50 PNGs e da compilação estão em `tmp/fase05-agent-status/`.

A repetição com o executável do tarball Linux x64 f05.15, nas mesmas condições e com a mesma sonda, mediu a borda direita do texto e a esquerda da barra em `1411`. A captura `send-disabled.png` mostra a mensagem completa, a coluna de rolagem e o botão **Tentar novamente**. A CLI oficial permaneceu sem conta, o catálogo ficou vazio, **Enviar** permaneceu desabilitado e o Studio encerrou com código zero. Log e capturas inspecionadas em `tmp/fase05-candidate-f05.15/copilot-gui-23cc8106/`. A homologação nos desktops nativos segue aberta, incluindo o Narrador adiado pelo responsável. [Identidade do pacote f05.15](task-05-correcoes-e-consolidacao.md#candidato-local-0140-f0515)

## Teclado dos diálogos e layout do painel do Agente (11/12/2026)

Os PRs #7 e #8, integrados na `master` em 11/12/2026 (`1afc94c` e `4779a3e`), entregaram duas mudanças desta área. A evidência é Headless; teclado físico, leitor de tela e desktop nativo não foram exercitados.

- Teclado dos diálogos de escolha ([MVP-D15](../../docs/MVP/08-decisoes-vigentes.md)): Esc sempre cancela; nos diálogos comuns, Enter aciona a primeira escolha e letras sublinhadas selecionam cada botão; diálogos destrutivos não têm Enter nem letras e mantêm o foco em Cancelar. Licenças, revisão de edições do agente e Ferramentas passam a fechar com Esc. Cobertura: `DialogKeyboardShortcutTests` e PNGs claro/escuro do diálogo; design system e MVP-011 atualizados no próprio PR.
- Layout: o painel do Agente acopla ao lado das abas sem cobrir editor e resultados, e o Explorer cede largura sem alterar a preferência salva. A sessão guarda tamanho e estado maximizado da janela, largura do painel do Agente, última visualização JSON/árvore e lateral Conexões/Arquivos. Cobertura: `WorkspaceLayoutPersistenceTests` e `WorkspaceRenderingTests`.

Após o merge, a solução compilou sem avisos e passaram Infrastructure.Agents.Tests (403/403) e UnitTests (3.873 aprovados, 20 ignorados). IntegrationTests, que contêm os PNGs, não foram reexecutados nessa conferência.

Não armazenar credenciais ou payloads sensíveis. Ao concluir, atualizar o estado de execução acima e os checklists com links para a evidência oficial. O estado dos requisitos continua no catálogo MVP.
