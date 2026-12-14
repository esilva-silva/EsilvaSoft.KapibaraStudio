# Tarefas por fase

[Início](../README.md) · [Estados](../STATUS.md) · [Modelo](../templates/tarefa.md)

P1 identifica entradas, fechamentos e riscos altos. P2 organiza o trabalho restante sem dispensá-lo. Dependências na ficha prevalecem sobre prioridade. Os caminhos do código apontam à fotografia inicial e devem ser atualizados quando o símbolo migrar.

## Subagentes

A coluna **Responsável** indica quem conduz a ficha, respeita o escopo e reúne as provas. **Revisão** indica quem confere os critérios de aceite e relata divergências. A dupla da ficha prevalece sobre a sugestão geral da [skill](../skills/README.md). Os nomes indicam famílias de modelos, sem fixar uma versão.

| Subagente | Trabalho indicado |
| --- | --- |
| Astra | Arquitetura, contratos entre projetos, segurança, concorrência e recuperação de dados. |
| Sol | Implementação C# e .NET, refatoração, NUnit, build e reprodução de falhas. |
| Terra | Avalonia, renderização, inspeção de PNGs, acessibilidade, idiomas e interação no Desktop. |
| Luna | Inventários, conferências mecânicas, rastreabilidade, índices e consolidação documental. |

Ao delegar, informe o ID, a skill, os arquivos permitidos e a revisão de partida. O responsável entrega o resultado e as limitações ao revisor. O revisor aponta o critério, a evidência e qualquer lacuna, sem editar os mesmos arquivos em paralelo. Registre quem efetivamente atuou. A indicação não inicia subagentes nem autoriza alterar código em uma ficha de levantamento.

## [Fase 00 — Diagnóstico e inventário verificável](../09-Fases/fase-00.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-00-001](../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md) | Mapear projetos e referências | P1 | Baixo | Luna | Sol |
| [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md) | Contar declarações com Roslyn | P2 | Baixo | Sol | Luna |
| [OC-00-003](../tasks/fase-00/OC-00-003-identificar-parciais-manuais.md) | Identificar parciais manuais | P2 | Baixo | Sol | Astra |
| [OC-00-004](../tasks/fase-00/OC-00-004-rastrear-interfaces-publicas.md) | Rastrear interfaces públicas | P2 | Baixo | Astra | Sol |
| [OC-00-005](../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md) | Localizar lacunas de testes | P2 | Baixo | Luna | Sol |
| [OC-00-006](../tasks/fase-00/OC-00-006-auditar-idiomas-e-chaves.md) | Auditar idiomas e chaves | P2 | Baixo | Luna | Terra |
| [OC-00-007](../tasks/fase-00/OC-00-007-mapear-dados-sensiveis.md) | Mapear dados sensíveis | P1 | Alto | Astra | Sol |
| [OC-00-008](../tasks/fase-00/OC-00-008-priorizar-divida-por-contexto.md) | Priorizar dívida por contexto | P1 | Baixo | Astra | Sol |

## [Fase 01 — Convenções e decisões arquiteturais](../09-Fases/fase-01.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-01-001](../tasks/fase-01/OC-01-001-delimitar-contextos.md) | Delimitar contextos | P1 | Baixo | Astra | Sol |
| [OC-01-002](../tasks/fase-01/OC-01-002-definir-regras-de-referencia.md) | Definir regras de referência | P2 | Baixo | Astra | Sol |
| [OC-01-003](../tasks/fase-01/OC-01-003-classificar-interfaces.md) | Classificar interfaces | P2 | Baixo | Astra | Sol |
| [OC-01-004](../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md) | Fixar critérios de decomposição | P2 | Baixo | Astra | Sol |
| [OC-01-005](../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md) | Definir convenções de tipos | P2 | Baixo | Sol | Luna |
| [OC-01-006](../tasks/fase-01/OC-01-006-definir-fronteiras-de-seguranca.md) | Definir fronteiras de segurança | P1 | Alto | Astra | Sol |
| [OC-01-007](../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md) | Registrar estratégia de compatibilidade | P1 | Baixo | Astra | Sol |

## [Fase 02 — Caracterização e guardas](../09-Fases/fase-02.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-02-001](../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md) | Caracterizar contratos de domínio | P1 | Médio | Sol | Luna |
| [OC-02-002](../tasks/fase-02/OC-02-002-proteger-isolamento-de-abas.md) | Proteger isolamento de abas | P1 | Alto | Sol | Astra |
| [OC-02-003](../tasks/fase-02/OC-02-003-proteger-recuperacao-de-sessao.md) | Proteger recuperação de sessão | P1 | Alto | Sol | Astra |
| [OC-02-004](../tasks/fase-02/OC-02-004-proteger-autorizacao-das-ferramentas.md) | Proteger autorização das ferramentas | P1 | Alto | Astra | Sol |
| [OC-02-005](../tasks/fase-02/OC-02-005-proteger-identidade-bson.md) | Proteger identidade BSON | P2 | Médio | Sol | Astra |
| [OC-02-006](../tasks/fase-02/OC-02-006-criar-guarda-de-dependencias.md) | Criar guarda de dependências | P2 | Médio | Sol | Astra |
| [OC-02-007](../tasks/fase-02/OC-02-007-criar-guarda-de-tipos-por-arquivo.md) | Criar guarda de tipos por arquivo | P2 | Médio | Sol | Luna |
| [OC-02-008](../tasks/fase-02/OC-02-008-proteger-localizacao-dinamica.md) | Proteger localização dinâmica | P1 | Médio | Sol | Terra |

## [Fase 03 — Piloto de contratos de atualização](../09-Fases/fase-03.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-03-001](../tasks/fase-03/OC-03-001-mapear-contratos.md) | Mapear contratos | P1 | Alto | Astra | Sol |
| [OC-03-002](../tasks/fase-03/OC-03-002-caracterizar-comportamento.md) | Caracterizar comportamento | P1 | Alto | Sol | Astra |
| [OC-03-003](../tasks/fase-03/OC-03-003-criar-projeto-abstractions.md) | Criar projeto Abstractions | P1 | Alto | Sol | Astra |
| [OC-03-004](../tasks/fase-03/OC-03-004-extrair-tipos.md) | Extrair tipos | P1 | Alto | Sol | Astra |
| [OC-03-005](../tasks/fase-03/OC-03-005-atualizar-consumidores.md) | Atualizar consumidores | P1 | Alto | Sol | Astra |
| [OC-03-006](../tasks/fase-03/OC-03-006-validar-piloto.md) | Validar piloto | P1 | Alto | Astra | Terra |

## [Fase 04 — Projetos de abstrações](../09-Fases/fase-04.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-04-001](../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md) | Isolar operações acompanhadas | P1 | Médio | Astra | Sol |
| [OC-04-002](../tasks/fase-04/OC-04-002-separar-contratos-de-conexoes.md) | Separar contratos de conexões | P2 | Médio | Sol | Astra |
| [OC-04-003](../tasks/fase-04/OC-04-003-separar-seguranca-e-segredos.md) | Separar segurança e segredos | P1 | Alto | Astra | Sol |
| [OC-04-004](../tasks/fase-04/OC-04-004-separar-contratos-de-sessao.md) | Separar contratos de sessão | P1 | Alto | Astra | Sol |
| [OC-04-005](../tasks/fase-04/OC-04-005-isolar-persistencia-compartilhada.md) | Isolar persistência compartilhada | P2 | Médio | Sol | Astra |
| [OC-04-006](../tasks/fase-04/OC-04-006-delimitar-portas-mongodb.md) | Delimitar portas MongoDB | P2 | Médio | Astra | Sol |
| [OC-04-007](../tasks/fase-04/OC-04-007-delimitar-contratos-do-console.md) | Delimitar contratos do Console | P2 | Médio | Sol | Astra |
| [OC-04-008](../tasks/fase-04/OC-04-008-dividir-contratos-de-inteligencia.md) | Dividir contratos de inteligência | P2 | Médio | Astra | Sol |
| [OC-04-009](../tasks/fase-04/OC-04-009-fechar-contratos-de-localizacao.md) | Fechar contratos de localização | P1 | Médio | Astra | Terra |

## [Fase 05 — Um tipo por arquivo](../09-Fases/fase-05.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-05-001](../tasks/fase-05/OC-05-001-separar-tipos-do-dominio.md) | Separar tipos do domínio | P1 | Médio | Sol | Luna |
| [OC-05-002](../tasks/fase-05/OC-05-002-desagrupar-tipos-de-aplicacao.md) | Desagrupar tipos de aplicação | P2 | Médio | Sol | Luna |
| [OC-05-003](../tasks/fase-05/OC-05-003-separar-auxiliares-de-infraestrutura.md) | Separar auxiliares de infraestrutura | P2 | Médio | Sol | Astra |
| [OC-05-004](../tasks/fase-05/OC-05-004-separar-estados-de-agentes.md) | Separar estados de agentes | P2 | Médio | Sol | Astra |
| [OC-05-005](../tasks/fase-05/OC-05-005-separar-tipos-de-apresentacao.md) | Separar tipos de apresentação | P2 | Médio | Sol | Terra |
| [OC-05-006](../tasks/fase-05/OC-05-006-separar-doubles-de-testes.md) | Separar doubles de testes | P2 | Médio | Sol | Luna |
| [OC-05-007](../tasks/fase-05/OC-05-007-recompor-parciais-de-persistencia.md) | Recompor parciais de persistência | P1 | Alto | Astra | Sol |
| [OC-05-008](../tasks/fase-05/OC-05-008-recompor-parciais-de-interface.md) | Recompor parciais de interface | P2 | Médio | Sol | Terra |
| [OC-05-009](../tasks/fase-05/OC-05-009-recompor-parciais-de-agentes.md) | Recompor parciais de agentes | P2 | Médio | Astra | Sol |
| [OC-05-010](../tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md) | Concluir varredura de tipos | P1 | Médio | Luna | Sol |

## [Fase 06 — Serviços de aplicação](../09-Fases/fase-06.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-06-001](../tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md) | Extrair preparação de solicitações | P1 | Médio | Sol | Astra |
| [OC-06-002](../tasks/fase-06/OC-06-002-isolar-historico-de-consultas.md) | Isolar histórico de consultas | P2 | Médio | Sol | Astra |
| [OC-06-003](../tasks/fase-06/OC-06-003-decompor-acompanhamento-de-operacoes.md) | Decompor acompanhamento de operações | P1 | Alto | Astra | Sol |
| [OC-06-004](../tasks/fase-06/OC-06-004-isolar-coordenacao-de-profiler.md) | Isolar coordenação de profiler | P2 | Médio | Astra | Sol |
| [OC-06-005](../tasks/fase-06/OC-06-005-separar-politica-de-schema.md) | Separar política de schema | P1 | Alto | Astra | Sol |
| [OC-06-006](../tasks/fase-06/OC-06-006-isolar-sugestoes-assincronas.md) | Isolar sugestões assíncronas | P1 | Alto | Sol | Astra |
| [OC-06-007](../tasks/fase-06/OC-06-007-revisar-composicao-de-servicos.md) | Revisar composição de serviços | P2 | Médio | Astra | Sol |
| [OC-06-008](../tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md) | Revisar erros de aplicação | P1 | Médio | Sol | Terra |

## [Fase 07 — Infraestrutura e persistência](../09-Fases/fase-07.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-07-001](../tasks/fase-07/OC-07-001-isolar-banco-local.md) | Isolar banco local | P1 | Alto | Astra | Sol |
| [OC-07-002](../tasks/fase-07/OC-07-002-proteger-sessao-persistida.md) | Proteger sessão persistida | P1 | Alto | Astra | Sol |
| [OC-07-003](../tasks/fase-07/OC-07-003-isolar-gravacao-de-perfil.md) | Isolar gravação de perfil | P1 | Alto | Astra | Sol |
| [OC-07-004](../tasks/fase-07/OC-07-004-separar-exportacao-de-bancos.md) | Separar exportação de bancos | P1 | Alto | Sol | Astra |
| [OC-07-005](../tasks/fase-07/OC-07-005-separar-previa-de-importacao.md) | Separar prévia de importação | P1 | Alto | Sol | Astra |
| [OC-07-006](../tasks/fase-07/OC-07-006-isolar-retomada-de-importacao.md) | Isolar retomada de importação | P1 | Alto | Astra | Sol |
| [OC-07-007](../tasks/fase-07/OC-07-007-revisar-mutacoes-e-indices.md) | Revisar mutações e índices | P1 | Alto | Astra | Sol |
| [OC-07-008](../tasks/fase-07/OC-07-008-conservar-limites-do-console.md) | Conservar limites do Console | P1 | Alto | Astra | Sol |

## [Fase 08 — Desktop e MVVM](../09-Fases/fase-08.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-08-001](../tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md) | Revisar composição da janela | P1 | Médio | Terra | Sol |
| [OC-08-002](../tasks/fase-08/OC-08-002-isolar-navegacao-do-explorer.md) | Isolar navegação do explorer | P2 | Médio | Sol | Terra |
| [OC-08-003](../tasks/fase-08/OC-08-003-isolar-execucao-por-aba.md) | Isolar execução por aba | P1 | Alto | Astra | Sol |
| [OC-08-004](../tasks/fase-08/OC-08-004-separar-edicao-de-conexoes.md) | Separar edição de conexões | P2 | Médio | Sol | Terra |
| [OC-08-005](../tasks/fase-08/OC-08-005-decompor-painel-do-agente.md) | Decompor painel do agente | P1 | Alto | Sol | Terra |
| [OC-08-006](../tasks/fase-08/OC-08-006-preservar-preferencias-e-atalhos.md) | Preservar preferências e atalhos | P2 | Médio | Terra | Sol |
| [OC-08-007](../tasks/fase-08/OC-08-007-validar-layout-responsivo.md) | Validar layout responsivo | P1 | Médio | Terra | Sol |

## [Fase 09 — Internacionalização e acessibilidade](../09-Fases/fase-09.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-09-001](../tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) | Definir catálogo efetivo | P1 | Médio | Luna | Sol |
| [OC-09-002](../tasks/fase-09/OC-09-002-incorporar-recursos-json.md) | Incorporar recursos JSON | P2 | Médio | Sol | Luna |
| [OC-09-003](../tasks/fase-09/OC-09-003-extrair-resolucao-de-traducoes.md) | Extrair resolução de traduções | P2 | Médio | Sol | Terra |
| [OC-09-004](../tasks/fase-09/OC-09-004-verificar-paridade-de-formatos.md) | Verificar paridade de formatos | P2 | Médio | Sol | Luna |
| [OC-09-005](../tasks/fase-09/OC-09-005-traduzir-mensagens-de-operacao.md) | Traduzir mensagens de operação | P2 | Médio | Sol | Terra |
| [OC-09-006](../tasks/fase-09/OC-09-006-atualizar-nomes-acessiveis.md) | Atualizar nomes acessíveis | P2 | Médio | Terra | Sol |
| [OC-09-007](../tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md) | Ensaiar inclusão de idioma | P1 | Médio | Luna | Terra |

## [Fase 10 — Agentes, autocomplete e IA local](../09-Fases/fase-10.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-10-001](../tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md) | Separar catálogo de ferramentas | P1 | Alto | Astra | Sol |
| [OC-10-002](../tasks/fase-10/OC-10-002-isolar-ciclo-de-turno.md) | Isolar ciclo de turno | P1 | Alto | Astra | Sol |
| [OC-10-003](../tasks/fase-10/OC-10-003-decompor-gestao-de-modelos.md) | Decompor gestão de modelos | P1 | Alto | Sol | Astra |
| [OC-10-004](../tasks/fase-10/OC-10-004-proteger-inferencia-local.md) | Proteger inferência local | P1 | Alto | Astra | Sol |
| [OC-10-005](../tasks/fase-10/OC-10-005-separar-autocomplete-deterministico.md) | Separar autocomplete determinístico | P1 | Alto | Sol | Astra |
| [OC-10-006](../tasks/fase-10/OC-10-006-revisar-isolamento-de-providers.md) | Revisar isolamento de providers | P1 | Alto | Astra | Sol |
| [OC-10-007](../tasks/fase-10/OC-10-007-validar-composicao-de-agentes.md) | Validar composição de agentes | P1 | Alto | Astra | Sol |

## [Fase 11 — Segurança, desempenho e qualidade](../09-Fases/fase-11.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-11-001](../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md) | Auditar privacidade ponta a ponta | P1 | Alto | Astra | Sol |
| [OC-11-002](../tasks/fase-11/OC-11-002-revisar-arquivos-e-processos.md) | Revisar arquivos e processos | P1 | Alto | Astra | Sol |
| [OC-11-003](../tasks/fase-11/OC-11-003-verificar-descarte-concorrente.md) | Verificar descarte concorrente | P1 | Alto | Astra | Sol |
| [OC-11-004](../tasks/fase-11/OC-11-004-medir-custo-de-grandes-volumes.md) | Medir custo de grandes volumes | P2 | Médio | Sol | Astra |
| [OC-11-005](../tasks/fase-11/OC-11-005-validar-dependencias-e-publicacao.md) | Validar dependências e publicação | P2 | Médio | Sol | Astra |
| [OC-11-006](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md) | Revisar métricas e duplicações | P1 | Médio | Astra | Sol |

## [Fase 12 — Validação final e consolidação](../09-Fases/fase-12.md)

| Tarefa | Objetivo | Prioridade | Risco | Responsável | Revisão |
| --- | --- | --- | --- | --- | --- |
| [OC-12-001](../tasks/fase-12/OC-12-001-reconciliar-grafo-final.md) | Reconciliar grafo final | P1 | Médio | Astra | Sol |
| [OC-12-002](../tasks/fase-12/OC-12-002-executar-regressao-nunit.md) | Executar regressão NUnit | P2 | Médio | Sol | Astra |
| [OC-12-003](../tasks/fase-12/OC-12-003-homologar-experiencia-desktop.md) | Homologar experiência desktop | P2 | Médio | Terra | Sol |
| [OC-12-004](../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md) | Ensaiar recuperação e reversão | P1 | Alto | Astra | Sol |
| [OC-12-005](../tasks/fase-12/OC-12-005-consolidar-evidencias.md) | Consolidar evidências | P1 | Médio | Luna | Astra |
