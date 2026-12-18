# Guia de uso

Para escolher um modelo ou atualizar uma instalação anterior, consulte [KapiCoder 1.2](contratos/kapicoder.md).

## Conectar e navegar

Cadastre um perfil, escolha conexão e conecte. Confirme banco/destino no cabeçalho da aba. O Explorer lista bancos, coleções e índices. Abrir uma coleção prepara uma nova consulta; execute quando desejar. Selecionar outra coleção não redireciona uma aba aberta.

Use abas separadas para trabalhos independentes. O Console pode referenciar conexões cadastradas pelo contrato existente; confirme cada destino antes de uma escrita.

## Preferências

Abra **··· → Preferências** para ajustar o Studio. A engrenagem do painel **Agente IA** abre a mesma janela em **Provedores de IA**, com o provedor do chat selecionado. A seleção nessa página serve para configurar o provedor e preserva a conversa em andamento.

Use **Ctrl+F** e procure, por exemplo, `UUID`, `fonte`, `GPU` ou `tokens`. A busca ignora maiúsculas e acentos. Clique no resultado ou pressione **Enter** para abrir o primeiro. **Esc** limpa a busca e, com a busca vazia, solicita o fechamento.

| Categoria | O que ajustar |
| --- | --- |
| Geral | Idioma e tema, também disponíveis na barra superior, e aprendizado de schema para todas as conexões. |
| Aparência e rascunhos | Fonte do editor e recuperação geral ou da conexão da aba ativa. |
| Identificadores | Modo de exibição e prévias de ObjectId e UUID, sem regravar dados. |
| Autocomplete | Dicionário, sugestões, contexto e uso de IA por atalho. |
| Agente local | Habilitação, modelo, perfil DirectML, formato das respostas de ferramentas e tempo ocioso. |
| Modelos de IA | Diretório, pacotes, modelo do autocomplete, downloads, estado e teste. |
| Hardware e desempenho | Aceleração, perfis de memória, tokens e tempo ocioso do autocomplete. |
| Provedores de IA | Disponibilidade, conta, CLI, teste de conexão e permissões por provedor. |

As três primeiras categorias têm efeito imediato. **Salvar** aplica em conjunto as alterações de autocomplete, agente local, modelos e hardware. Você pode mudar de página antes de salvar. Ao fechar com alterações pendentes, **Descartar** abandona essas edições e **Cancelar** mantém a janela aberta. **Testar modelo** salva esses ajustes antes do teste. **Testar conexão** verifica o provedor sem enviar um prompt.

Em **Geral**, a opção **Aprender schema com os resultados das consultas** vem ativada. O Studio usa resultados completos de `find` e `findOne` que você já recebeu para guardar localmente nomes de campos, tipos e contagens. Esse aprendizado não faz outra consulta nem guarda os valores dos documentos.

Desativar a opção interrompe novas coletas em todas as conexões e descarta o aprendizado pendente. Gravações já autorizadas podem terminar. Reativar vale para as próximas execuções. O que já foi aprendido permanece disponível conforme as permissões de leitura. As opções de amostragem e as permissões do agente continuam independentes. Se a sessão estiver ilegível, o Studio mantém a coleta e o controle desativados até conseguir restaurar as preferências.

O Studio verifica os pacotes locais e o hardware ao entrar em Agente local, Modelos de IA ou Hardware e desempenho. A lista remota é solicitada em Modelos de IA quando há uma fonte configurada. Para iniciar um download, clique em **Baixar**. Depois de fechar Preferências, acompanhe ou cancele o download na barra de estado.

Em Provedores de IA, escolha o provedor e abra **Permissões**. O login e a autorização para enviar dados são decisões separadas. A janela de permissões mantém seus próprios controles de consentimento e gravação.

A janela de permissões segue o padrão de Preferências. A lateral mostra o provedor, a pasta do workspace e as seções: Destino e dados, Workspace e arquivos, Tools, Contexto automático, Confirmações, Histórico e privacidade e, para provedores externos, Autorização de envio. Em **Tools**, a lista de disponibilidade mostra cada ferramenta que as permissões podem liberar. Para cada uma, informa se está disponível no modo Agente com os ajustes da tela, ainda não salvos, ou qual ajuste ou contexto falta. Por exemplo, `propose_file_edit` só aceita arquivos do workspace com uma pasta aberta em Arquivos; sem ela, propõe somente na aba ativa. O agente local não precisa de autorização de destino, e a janela não indica envio bloqueado para ele.

## Console e resultados

O Console é o modo principal. F5 executa o script inteiro; Ctrl+Enter executa seleção ou statement identificado pelo parser. Não há fallback para executar tudo quando a identificação falha. Variáveis vivem dentro da execução atual; inclua declarações necessárias na seleção.

```javascript
const orders = db.getCollection("Orders");
orders.find({ Status: "Completed" }).sort({ CreatedAt: -1 }).limit(100);
orders.aggregate([
  { $match: { Status: "Completed" } },
  { $group: { _id: "$CustomerId", Total: { $sum: "$Total" } } }
]);
```

O contrato é um subconjunto de JavaScript/MongoDB, não toda API mongosh. Cursores são limitados e materializados conforme execução; limit(0) não carrega tudo. Consulte Resultados, Mensagens e Erros da própria execução. JSON/Árvore preservam tipos suportados; exportar JSON/CSV exporta a página carregada.

Inserção, edição e exclusão exigem destino correto e proteções aplicáveis. Cópia projetada não substitui documento integral para editar. Cancelar interrompe a operação daquela aba quando possível, sem desfazer comandos já enviados.

Na edição ou exclusão a partir de um documento recuperado, mudanças concorrentes de caixa no texto ou de tipo BSON numérico podem causar conflito. Se o Studio sinalizar conflito, recarregue o documento para conferir a versão atual antes de repetir a operação.

## Arquivos, histórico e sessão

Ctrl+T cria aba; Ctrl+O abre; Ctrl+S salva; Ctrl+Shift+S salva como; Ctrl+Shift+O abre/troca a pasta da workspace. Ctrl+Tab/Ctrl+Shift+Tab alternam abas; Ctrl+W fecha respeitando alterações e execução. Histórico e consultas salvas permitem retomar texto, sem executar automaticamente.

Configure retenção de rascunhos conforme privacidade geral e da conexão; Input JSON exige opt-in. Erros de gravação/recuperação devem permanecer visíveis. Não descarte arquivo/sessão ilegível como se estivesse vazio.

Rascunhos antigos de Script/mongosh e Agregação abrem como Texto, com aviso de origem e execução desativada. O conteúdo permanece intacto. Em Opções, copie a entrada JSON recuperada ou controle sua persistência; use “Adaptar texto no Console (sem executar)” somente quando quiser preparar o conteúdo para o Console. Essa ação não converte o pipeline nem executa comandos. Arquivos JavaScript comuns continuam abrindo no Console; arquivos reabertos do histórico com entrada JSON antiga recebem recuperação explícita.

## Sugestões e agentes

No modo **Agente** da IA local, anexe o conteúdo da aba e permita propostas de edição para receber uma consulta para revisão, mesmo em uma aba sem título. Para ver só o código, peça uma resposta no chat. Confira o destino e os campos antes de aplicar. A proposta não salva nem executa a consulta.

O texto de um `find({})` pode não revelar os campos. Se quiser compartilhá-los, forneça um exemplo sem dados sensíveis ou autorize a ferramenta de resultados da última execução humana da aba. O agente também pode usar o schema já armazenado, conforme as permissões. A ferramenta de contexto da aba fornece metadados e não inclui os resultados.

Ctrl+Espaço abre autocomplete determinístico. Tab aceita ghost e Escape descarta. Ctrl+; solicita IA local explicitamente, se habilitada e com pacote compatível; revise antes de aceitar. Para incluir a entrada JSON no pedido de autocomplete, habilite a fonte do painel e marque a opção de incluir entrada JSON no contexto da IA local. Sem modelo, edição e autocomplete normal continuam disponíveis.

Quando o cursor está no meio de um operador ou método reconhecido no Console, a prévia de IA pode conter só a parte que falta entre os caracteres existentes. Tab insere a prévia no cursor.

Em uma ordenação por um só campo, você pode indicar a direção em um comentário na linha anterior, como `// Ordenar por nome em ordem crescente`. O autocomplete explícito usa essa instrução quando a sugestão é uma direção numérica. Revise a prévia antes de aceitar.

Abra Agente IA por Ctrl+Shift+A. Selecione provider/modelo disponível, contexto e permissões; envie pelo botão ou Ctrl+Enter no composer. Revise propostas e destino antes de aplicar. Consentimento de resultados/diagnósticos se refere a execução humana capturada: agente não consulta documentos nem escreve no MongoDB.

No painel **Agente IA**, escolha **IA local** e abra a lista ao lado do modo **Agente**. Escolha um pacote instalado para usá-lo na próxima mensagem e nas novas conversas. A escolha fica salva em **Preferências → Agente local** sem alterar o autocomplete. O histórico visível e o rascunho permanecem na conversa. A nova sessão local pode usar trocas recentes de texto concluídas nesta execução, dentro do orçamento de contexto. Para voltar à seleção por memória, escolha **Automático** quando houver perfis instalados. Abra novamente a lista para verificar instalações e remoções. Downloads continuam em **Modelos de IA**.

Com a IA local, as preferências de IA listam em cada papel só os pacotes que servem a ele: no autocomplete, pacotes com autocomplete; no agente, pacotes de agente com contrato conhecido ou pacotes FIM com chat. Uma escolha já salva continua visível mesmo fora da lista. O agente só pode seguir o modelo do autocomplete quando esse pacote também serve ao agente; caso contrário, o botão Usar modelo do autocomplete fica desabilitado e, se essa escolha já estava salva, as preferências a mantêm e avisam que o agente precisa de um modelo próprio. No painel, Raciocínio e o orçamento de tokens seguem os limites do pacote; quando o modelo sempre raciocina, a opção fica marcada e bloqueada, com a explicação na dica, e só o orçamento muda. O raciocínio aparece no painel e não é guardado no histórico, salvo com a opção de retenção. Em Perfil do agente (DirectML), Automático escolhe, antes de carregar, o maior perfil KapiCoder Agent instalado que cabe na memória livre da GPU. Escolher Nano, Lite, Standard ou Standard INT4 fixa o perfil e mostra um aviso, porque a verificação de memória deixa de valer. Perfis ainda não publicados aparecem marcados. Se o perfil não couber, o agente reduz o contexto, desce para um perfil menor ou fica indisponível com uma mensagem. Em Formato das respostas de ferramentas, Automático deixa o Studio escolher; JSON compacto e TOON em dados tabulares fixam a escolha. A opção só vale para pacotes com o contrato `local-agent-qwen3-v2`, e TOON só é usado no Kapi Ocean. O modelo do agente é descarregado após 5 minutos ociosos (configurável) e quando falta memória sem geração em andamento. Falhas do agente local trazem mensagem própria, por exemplo quando o pedido não cabe na janela de contexto ou o modelo pede uma ferramenta não permitida.

Se o Studio fechar durante um turno local com histórico habilitado, reabrir a conversa recupera as mensagens já gravadas e mostra que o turno foi interrompido. O pedido não é reenviado automaticamente.

Copilot exige instalação oficial compatível e conta elegível. Caminho explícito inválido gera diagnóstico sem fallback. Opt-out de histórico local não promete apagar dados remotos nem histórico anterior.

## Gestão e transferência

Use jornadas disponíveis para bancos/coleções, índices, views e validadores, respeitando permissões e confirmações. Importação JSON/NDJSON/CSV e pacotes lógicos têm políticas de colisão e recuperação explícitas. Revise destino e relatório; pacote lógico não substitui backup operacional.

Se a importação de um pacote lógico mostrar **Falha na validação da origem**, confira o diagnóstico na barra de status. Em caso de divergência de SHA-256, selecione uma cópia íntegra do pacote e refaça a prévia antes de confirmar.

Ao editar somente o pipeline de uma view, deixe a origem em branco. O Studio consulta a definição atual e envia essa origem com o novo pipeline. A alteração requer as permissões de `collMod` no servidor. [MongoDB 8.0](https://www.mongodb.com/docs/v8.0/reference/command/collmod/)

## Atualizar e recuperar a sessão

- No Windows portátil e no Linux portátil, salve o trabalho e use **Atualizar** quando o Studio oferecer uma versão. Se a troca falhar, leia o erro, libere o acesso ao diretório de instalação e use **Tentar instalar**. Após reabrir, confira a versão e os rascunhos esperados.
- No Linux gerenciado, abra a página do release pelo diálogo e baixe o pacote já publicado para a sua arquitetura. Confira o SHA-256 e execute o comando exibido para o seu gerenciador. [Formatos e comandos](07-distribuicao-e-suporte.md#linux-gerenciado-layout-e-comandos)
- Antes de um downgrade ou ao encontrar uma sessão ilegível, feche todas as instâncias e preserve uma cópia da pasta de dados. Confirme se a versão escolhida abre uma cópia dos dados antes de substituir a instalação. Para recuperar uma sessão ilegível, preserve os arquivos originais e restaure uma cópia íntegra com o Studio fechado. [Locais dos dados e recuperação](07-distribuicao-e-suporte.md#dados-locais-e-recuperação)

As limitações de modelo, provider, plataforma e homologação estão no [estado](02-requisitos-e-estado.md).

## BSON e UUID sem perda de tipo

Use construtores explícitos no Console e Extended JSON canônico nos arquivos/campos JSON. Texto que parece UUID continua string. Exemplo de filtro/valores (não executa por ser documentação):

```javascript
db.getCollection("Orders").find({
  _id: ObjectId("64b000000000000000000001"),
  CustomerId: UUID("00112233-4455-6677-8899-aabbccddeeff")
});
const values = {
  Count: NumberLong("9007199254740993"),
  Price: NumberDecimal("19.90"),
  CreatedAt: ISODate("2026-11-06T12:00:00.000Z")
};
```

NumberLong fora da precisão segura usa texto; não passar por Number JavaScript. UUID é Standard/subtype 4; CSUUID é C# legacy/subtype 3 (o nome anterior CGUUID continua aceito na entrada, mas a IDE exibe e gera CSUUID), JUUID é Java legacy/subtype 3, GUUID é alias Standard. A preferência de exibição não muda o significado do construtor. Legado de origem desconhecida permanece binário canônico; não adivinhar byte order. Valores inválidos devem falhar antes de acessar o servidor.

Exemplo Extended JSON preserva inteiro longo:
```json
{"Count":{"$numberLong":"9007199254740993"},"Price":{"$numberDecimal":"19.90"}}
```

## Passos de gestão e transferência

1. Conecte uma aba Mongo e confirme seu banco. Abra **Mais ações → Ferramentas do banco de dados**; escolha **Coleções**, **Índices** ou **Transferir** conforme tarefa.
2. Em Coleções, configure nome/opções ou view/validador e revise o alvo; confirmar remoção exige contexto explícito. Em Índices, revise chaves ordenadas e opções, crie/remova e releia o estado. Copiar script não executa a operação.
3. Em Transferir, **Exportar banco selecionado** gera pacote com manifest.json e arquivos Extended JSON por coleção; views/definições são registradas no manifesto. Revise limite por coleção e omissões. Isso difere de **Exportar página** JSON/CSV dos Resultados.
4. Para pacote, selecione a pasta do manifesto e o banco de destino, revise validação de arquivos/hashes/contagens e colisões. Reject é padrão e exige destino vazio. Upsert precisa confirmação explícita e só reutiliza coleções do pacote, sem views/namespaces extras.
5. Para arquivo avulso, use **Importar documentos**, selecione JSON array/NDJSON/CSV, database e coleção; revise prévia e mapeie colunas CSV para os tipos desejados.
6. Upsert substitui integralmente o documento com mesmo _id, removendo campos ausentes. Pode deixar escrita parcial; não há rollback. Import em destino populado não oferece checkpoint/reinício nem restauração de definições.
7. Se aparecer **Revisar importação interrompida**, carregue origem/opções novamente. O reinício elegível revalida fonte e plano e recomeça do documento zero quando o destino está vazio, incluindo lotes de resultado incerto. Divergência ou destino ocupado exige revisão manual. Após a conclusão, o recibo sai da lista de pendências e uma nova importação exige nova confirmação.

Profiler com novas capturas, killOp, validate/compact, parâmetros runtime e gestão de usuários/papéis foram retirados. Diagnóstico necessário às operações cotidianas permanece. Tickets antigos do profiler continuam acessíveis nas ferramentas: selecione o registro e a conexão de origem, confirme o banco e solicite a restauração explicitamente. Abrir a tela não altera o servidor; falhas e conflitos conservam o ticket. Operações humanas suportadas de schema são distintas das tools de agentes, que não amostram documentos.
