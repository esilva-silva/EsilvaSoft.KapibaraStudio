# Roteiro de execução

[Início](README.md) · [Estado](STATUS.md) · [Fichas](tasks/README.md)

| Fase | Finalidade | Tarefas | Entrada | Fechamento |
| --- | --- | --- | --- | --- |
| [00 — Diagnóstico e inventário verificável](09-Fases/fase-00.md) | Reproduzir o levantamento e registrar lacunas por contexto | 8 | [OC-00-001](tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md) | [OC-00-008](tasks/fase-00/OC-00-008-priorizar-divida-por-contexto.md) |
| [01 — Convenções e decisões arquiteturais](09-Fases/fase-01.md) | Fixar responsabilidades e critérios de revisão | 7 | [OC-01-001](tasks/fase-01/OC-01-001-delimitar-contextos.md) | [OC-01-007](tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md) |
| [02 — Caracterização e guardas](09-Fases/fase-02.md) | Proteger comportamento antes de mover código | 8 | [OC-02-001](tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md) | [OC-02-008](tasks/fase-02/OC-02-008-proteger-localizacao-dinamica.md) |
| [03 — Piloto de contratos de atualização](09-Fases/fase-03.md) | Extrair cinco tipos e verificar armazenamento | 6 | [OC-03-001](tasks/fase-03/OC-03-001-mapear-contratos.md) | [OC-03-006](tasks/fase-03/OC-03-006-validar-piloto.md) |
| [04 — Projetos de abstrações](09-Fases/fase-04.md) | Isolar assinaturas compartilhadas | 9 | [OC-04-001](tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md) | [OC-04-009](tasks/fase-04/OC-04-009-fechar-contratos-de-localizacao.md) |
| [05 — Um tipo por arquivo](09-Fases/fase-05.md) | Transformar parciais manuais em colaboradores | 10 | [OC-05-001](tasks/fase-05/OC-05-001-separar-tipos-do-dominio.md) | [OC-05-010](tasks/fase-05/OC-05-010-concluir-varredura-de-tipos.md) |
| [06 — Serviços de aplicação](09-Fases/fase-06.md) | Isolar políticas dos adaptadores | 8 | [OC-06-001](tasks/fase-06/OC-06-001-extrair-preparacao-de-solicitacoes.md) | [OC-06-008](tasks/fase-06/OC-06-008-revisar-erros-de-aplicacao.md) |
| [07 — Infraestrutura e persistência](09-Fases/fase-07.md) | Separar persistência, operações e recuperação | 8 | [OC-07-001](tasks/fase-07/OC-07-001-isolar-banco-local.md) | [OC-07-008](tasks/fase-07/OC-07-008-conservar-limites-do-console.md) |
| [08 — Desktop e MVVM](09-Fases/fase-08.md) | Reduzir responsabilidades da janela principal | 7 | [OC-08-001](tasks/fase-08/OC-08-001-revisar-composicao-da-janela.md) | [OC-08-007](tasks/fase-08/OC-08-007-validar-layout-responsivo.md) |
| [09 — Internacionalização e acessibilidade](09-Fases/fase-09.md) | Externalizar quatro catálogos | 7 | [OC-09-001](tasks/fase-09/OC-09-001-definir-catalogo-efetivo.md) | [OC-09-007](tasks/fase-09/OC-09-007-ensaiar-inclusao-de-idioma.md) |
| [10 — Agentes, autocomplete e IA local](09-Fases/fase-10.md) | Isolar ferramentas, sessão e inferência | 7 | [OC-10-001](tasks/fase-10/OC-10-001-separar-catalogo-de-ferramentas.md) | [OC-10-007](tasks/fase-10/OC-10-007-validar-composicao-de-agentes.md) |
| [11 — Segurança, desempenho e qualidade](09-Fases/fase-11.md) | Revisar riscos residuais e custos | 6 | [OC-11-001](tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md) | [OC-11-006](tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md) |
| [12 — Validação final e consolidação](09-Fases/fase-12.md) | Reconciliar contratos e resultados por plataforma | 5 | [OC-12-001](tasks/fase-12/OC-12-001-reconciliar-grafo-final.md) | [OC-12-005](tasks/fase-12/OC-12-005-consolidar-evidencias.md) |

## Como dividir o trabalho

A ficha de abertura exige o encerramento anterior. Dentro da fase seguir as dependências indicadas. Quando duas mudanças atingirem o mesmo contrato ou registro de DI, integrar uma por vez e repetir as provas do consumidor.

- **00–02** — Confirmar linha de base, revisar decisões e adicionar proteção. A análise inicial disponível não conclui o levantamento semântico.
- **03–04** — Parar a replicação se o piloto produzir ciclo, alteração de ABI sem tratamento ou falha de descarte.
- **05–10** — Entregar lotes pequenos por símbolo e contexto. A fase 05 resolve estrutura física. As demais verificam o comportamento e especializam colaboradores. Em 10 executar IA local antes da revisão de Copilot.
- **11–12** — Rever riscos já acompanhados nos lotes e consolidar a matriz de plataformas. Uma lacuna nativa mantém seu aceite aberto.
