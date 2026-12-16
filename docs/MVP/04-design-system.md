# Design system

Os seis ícones comerciais, com variantes para os temas claro e escuro, seguem as identidades de [KapiCoder 1.2](contratos/kapicoder.md).

Em Agente local, o perfil automático e o Dew oferecem seleção de dispositivo do Dew, com diagnóstico da sessão ativa. A escolha de hardware do autocomplete permanece independente.

## Organização e medidas

Preservar experiência desktop de edição prolongada: barra superior, lateral Conexões/Arquivos, abas com destino explícito, editor acima dos resultados e barra de estado. Explorer navega; área central prioriza trabalho aberto. Abrir/trocar pasta não fecha documentos nem executa conteúdo.

Janela inicial 1440×900, mínima 960×620; Explorer inicial 260, ajustável 200–420; editor/resultados em torno de 60/40, mínimos 180/140; divisores de 5 unidades lógicas. A sessão restaura o layout ao reabrir: tamanho normal da janela e se estava maximizada (sem posição; limitado à área útil da tela e ao mínimo), largura do Explorer, proporção editor/resultados, lateral Conexões/Arquivos (reabrir a pasta salva não troca a lateral), última visualização de resultados JSON/árvore (abas restauradas e novas; abas abertas mantêm a própria escolha) e largura do painel Agente IA. Modal deve caber na proprietária com conteúdo rolável. Controles usam recursos/medidas existentes e espaçamentos múltiplos de 4.

Painel Agente IA fica à direita, largura inicial 380, mínima 320 e máxima 560; preserva pelo menos 690 para a área de abas. Para acoplar, o Explorer cede largura temporariamente (até 200, sem alterar a largura salva, devolvida ao recolher o painel); só sem espaço mesmo assim o painel ocupa superfície própria com retorno explícito ao editor. Restaurar a sessão nunca abre o painel sobre as consultas: em janela estreita demais para acoplar, ele inicia recolhido e a superfície própria abre apenas por ação explícita. Não restaurar assistente por aba nem criar chat separado de workflow. Opção de provider que o pacote não permite alterar permanece visível, no estado efetivo e bloqueada, com o motivo em dica exibida também com o controle desabilitado; é o caso de Raciocínio em modelo local que sempre raciocina. Código de erro ou de indisponibilidade do agente local sempre tem mensagem legível nos quatro idiomas; o código cru só aparece como complemento.

O seletor de modelo do compositor local mostra os pacotes compatíveis com variante e aceleração. A dica identifica a escolha completa. Um aviso indica perfil fixo e a opção Automático retorna à seleção por memória. Bloquear a troca durante turnos locais e durante a aplicação. Se falhar, restaurar a seleção anterior e mostrar o erro junto do seletor.

Quando a mensagem de disponibilidade do agente precisa de rolagem vertical, a barra ocupa uma coluna própria e o texto quebra linhas dentro da área restante.

O raciocínio identificado pelo provedor permanece no bloco próprio, separado da resposta do agente. Consultas propostas no modo Agente usam a revisão de alterações da aba de origem, inclusive em abas sem título.

## Preferências

A janela modal de Preferências tem tamanho preferencial de 1120 × 760, mínimo de 740 × 460 e margens de 20 na proprietária. A lateral mede 240 ou 200 abaixo de 980 de largura. A busca fica acima da navegação rolável. O painel de detalhes tem cabeçalho, rolagem própria e rodapé fixo. Cada categoria preserva sua rolagem durante a visita.

Use ícones vetoriais, seleção com fundo e peso de texto, títulos de 16, rótulos de 13 e descrições de 12. Nas linhas simples, alinhe o controle à direita. Abaixo de 560 de largura útil da linha, coloque campos sob o rótulo e mantenha interruptores ao lado. A prévia conjunta de ObjectId e UUID usa duas colunas a partir de 680 de área disponível.

O menu abre Geral. A engrenagem do chat abre Provedores de IA. Ctrl+F foca a busca, Enter abre o primeiro resultado e Esc limpa a busca antes de solicitar o fechamento. A saída com edições pendentes de autocomplete ou IA local oferece Salvar, Descartar e Cancelar. Consulte o [guia](05-guia-de-uso.md#preferências).

A janela Permissões do agente usa os mesmos estilos de Preferências (`Preferences/PreferenceStyles.axaml`). A lateral mede 220, ou 200 abaixo de 760, e começa por provedor e pasta. Ícones vetoriais identificam as seções, e a seleção usa fundo e peso de texto. O cabeçalho mostra o ícone, o título e a descrição da seção. Cada seção é uma lista de linhas com interruptor à direita e preserva a própria rolagem durante a visita. O rodapé fixo tem status, Fechar e Salvar permissões; abaixo de 760, o status fica acima das ações. A disponibilidade das ferramentas usa texto e ícone (✓/×), além de cor, e cada linha expõe nome, estado e motivo como nome acessível.

Em Geral, o interruptor de aprendizado de schema usa o rótulo localizado como nome acessível e termo de busca. A descrição informa o que se grava, o alcance em todas as conexões e a retenção. O ajuste é imediato e fica desativado enquanto não houver sessão legível.

## Hierarquia, tema e localização

Usar recursos semânticos dinâmicos, temas claro/escuro e estados distinguíveis por texto/ícone, além de cor. Tipografia do painel: Inter 13, metadados 12, título 16 e código 14, respeitando fallback CJK. Código, ghost text, seleção e diagnóstico preservam contraste e a geometria do texto; referência mínima de contraste textual 4,5:1.

pt-BR inicial, en fallback e suporte existente es/zh-CN. Trocar o idioma atualiza rótulos, estados e nomes acessíveis sem alterar scripts, resultados, identificadores BSON ou credenciais. O seletor de idioma acomoda o nome da opção selecionada. Os rótulos e os estados da pasta no painel Arquivos acompanham o idioma da interface. Textos longos quebram, a rolagem é local e as ações de confirmação, aplicação e cancelamento permanecem alcançáveis.

O nome visível e acessível de cada tema acompanha o idioma da interface. A preferência de sessão mantém o identificador existente do tema. Estados de apresentação dos resultados e mensagens de sessão e de operações acompanhadas mudam de idioma mesmo após terem sido exibidos. A tradução preserva o conteúdo dos resultados e os detalhes recebidos dos serviços.

## Interação

Destino aparece no cabeçalho; execução/carregamento, ausência de modelo, erro, resultado vazio, rascunho pendente e falha de persistência são explícitos. Confirmação não confunde negação, expiração e indisponibilidade. Propostas mostram diff, conflito e Undo, sem salvar/consultar automaticamente.

Cada aba do workspace expõe seu título visível como nome acessível e o destino como descrição complementar.

Na janela Conexões, cada item da lista expõe o nome visível do perfil como nome acessível.

Ao recarregar a lista de perfis após **Testar conexão**, uma mudança apenas no horário da conexão mantém o Explorer conectado e preserva o destino da aba.

O editor expõe nome, foco e valor de texto à automação de acessibilidade, com proteção de somente leitura nas áreas de resultados. `F6` alterna entre o editor e o painel lateral. Ao sair do editor, o foco vai ao item selecionado da árvore ou ao primeiro item disponível. As linhas da árvore de conexões expõem o rótulo exibido, incluindo o estado quando presente. Com o painel vazio, o foco vai à busca de conexões ou ao botão de abrir pasta.

Rascunhos dos modos retirados abrem em Texto com aviso localizado de origem e execução desativada. Opções mantém entrada JSON recuperada, controle de persistência e ação explícita de adaptação ao Console sem execução. Esses controles devem caber na janela mínima; o editor mantém sua rolagem local e o rótulo de persistência permanece inteiro.

Autocomplete normal usa ghost determinístico e lista Ctrl+Espaço. IA só é chamada por `Ctrl+;`; Tab aceita prévia, Escape descarta. Descartar prévia/lista tem precedência sobre cancelar consulta. Ctrl+. não é padrão. Ctrl+Espaço pode conflitar com IME: existe override persistido, sem prometer tela de edição de atalhos.

O editor encaminha ao IME do sistema as mudanças de posição do cursor e de seleção. A lista nativa de candidatos acompanha o ponto de inserção conforme os recursos do IME ativo. O texto em composição aparece sublinhado junto ao cursor. A composição fecha as sugestões do Studio e só altera o documento quando o IME confirma a entrada.

Diálogos de escolha (por exemplo, Fechar aba → Salvar/Descartar/Cancelar): Esc sempre cancela sem escolher. Nos diálogos comuns, a primeira escolha é a ação principal, recebe o foco inicial e responde a Enter; cada botão mostra uma letra sublinhada, acionada sem modificador ou com Alt (Salvar S, Descartar D, Cancelar C). As letras são atribuídas pela primeira letra livre, ignorando acentos; rótulos sem letra latina livre ficam sem atalho. Nos diálogos destrutivos (remover, excluir, sobrescrever, interromper, confirmar escrita/mutação, fechar sem recuperação, aprovação do agente e saída da CLI) não há Enter nem letras: o foco inicial fica em Cancelar e confirmar exige clique ou Tab até o botão. No pedido de nome, Enter confirma e Esc cancela. Janelas auxiliares fecham com Esc quando nenhum controle interno o consome.

Agente: Ctrl+Shift+A abre/foca/recolhe conforme foco; Enter quebra linha e Ctrl+Enter envia no composer. Escape no composer não cancela turno. Cancelar execução é ação explícita. Atalhos do editor não executam consulta enquanto foco pertence ao agente. F6 permite sair do editor/retornar da superfície própria.

O orçamento de raciocínio exibe a seleção do provedor ativo. Quando a lista de opções é substituída, uma seleção vazia temporária preserva a preferência salva para o provedor. O orçamento e o prazo de retenção têm linhas próprias, com rótulos que quebram texto e seletores dentro do painel de 320 a 560 unidades. O trecho do compositor que contém essas preferências usa rolagem vertical local quando necessário.

Uma conversa local recuperada com turno pendente mostra um aviso no histórico no mesmo componente de avisos do painel; nenhum indicador de execução reaparece.

Em **Ferramentas → Transferir**, o resultado do pacote lógico vem antes da importação avulsa e da revisão de importação interrompida. Cada seção ocupa sua própria linha na área rolável.

O campo somente leitura do pacote lógico expõe o nome acessível localizado **Resultado da importação do pacote** e mantém o texto do resultado disponível ao leitor de tela.

Se a validação da origem falhar durante a importação de um pacote lógico, o painel de resultado mostra **Falha na validação da origem** com os últimos contadores disponíveis. A barra de status exibe o diagnóstico da operação.

Após um reinício concluído, **Revisar importação interrompida** retira o recibo concluído da lista e preserva os demais. Se o recibo concluído estava selecionado, o formulário volta à ação normal de importação. Uma nova importação exige nova confirmação.

## Verificação visual

Mudanças exigem PNGs reais gerados pelos testes, inspeção documentada de claro/escuro, quatro idiomas, textos longos, estados relevantes e escalas 100/150/200% em dimensões aplicáveis. Não alterar goldens para esconder regressão. Headless não substitui foco, teclado, IME, leitor de tela nem diálogos nativos.

As medidas, tokens, interação e matriz de verificação deste documento são a referência completa da interface. Notas cronológicas anteriores não reativam modos ou fluxos substituídos.

## Tokens e medidas detalhadas

Barra superior 40/inferior 36; ação Cancelar tem alvo de 28 unidades lógicas. Controles comuns 32, linhas Explorer 28 e cantos raio 4. Modal conexões 800×560, limitada à proprietária. Editor/saídas rolam independentemente, sem rolagem global central.

| Token | Claro | Escuro |
| --- | --- | --- |
| WorkspaceBackground | #F7F9FC | #0B1020 |
| PanelBackground | #FFFFFF | #151D2E |
| SecondaryBackground | #EEF3F9 | #111827 |
| PrimaryText | #162033 | #F1F5F9 |
| SecondaryText | #475569 | #94A3B8 |
| AccentBrush | #1B6EDC | #38A8FF |
| OnAccentBrush | #FFFFFF | #0F172A |
| SelectionBrush | #D9EAFE | #193B67 |
| SuccessBrush | #166534 | #3DDC97 |
| WarningBrush | #92400E | #FBBF24 |
| ErrorBrush | #B91C1C | #FB7185 |
| DividerBrush | #CBD5E1 | #334155 |
| ControlBorderBrush | #64748B | #94A3B8 |
| HoverBrush | #E6EEF8 | #26334A |
| AccentHoverBrush | #155EC4 | #60B9FF |
| AccentPressedBrush | #124FA6 | #2589E8 |
| BrandAccentBrush | #7357E8 | #9B7BFF |

Metadados selecionados usam PrimaryText. Foco/limites necessários ao controle: contraste 3:1; textos/placeholders: 4,5:1, inclusive botão normal/hover/pressionado. Sistema é tema inicial, com alternância imediata/persistida.

Código usa 14/entrelinha 21, ajustável 12–20 com proporção 1,5; fallback Cascadia Mono, JetBrains Mono, Consolas, DejaVu Sans Mono, monospace. Preservar MongoTextEditor/AvaloniaEdit; descrições históricas de TextBox não são implementação vigente.

Ensaiar 960×620, 1366×768 e 1920×1080, escalas 100/150/200%, claro/escuro e idiomas aplicáveis. São tamanhos de teste, distintos da janela inicial 1440×900. Conferir alvo Cancelar 28, foco visível, Tab/Shift+Tab, ações alcançáveis na rolagem e retorno do modal à origem.

Barra de estado mostra texto, progresso conhecido/indeterminado, percentual quando conhecido, descrição com dica e operações adicionais, sem overlay bloqueante. Rascunho permanece visível. Nenhuma dessas matrizes é declarada reexecutada nesta revisão.
