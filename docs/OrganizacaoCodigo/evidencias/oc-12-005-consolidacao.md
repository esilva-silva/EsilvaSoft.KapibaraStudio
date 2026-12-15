# OC-12-005 — Consolidação das evidências

[Ficha](../tasks/fase-12/OC-12-005-consolidar-evidencias.md) · [Fase 12](../09-Fases/fase-12.md) · [Estado](../STATUS.md)

Em 15/12/2026, Luna consolidou as provas das 96 fichas das fases OC. A revisão de código validada pela regressão final é `01a067847275e31fc724b269009519c7c058605f`, congelada no manifesto de 5.028 arquivos `2c3431697ad2e252242c750fabc995143ce6b93b9e209042d04ac7ebef8b6c2c`. A revisão `83579ce8` reúne o fechamento documental até a OC-12-004. Na revisão do ensaio de recuperação, os 3.444 arquivos de `src/` e `tests/` conferiram com `01a06784`.

## Matriz dos 13 lotes

Cada linha aponta ao registro acumulado do lote. A homologação manual tem alcance próprio, indicado nas evidências de cada cenário.

| Lote | Registro de evidência | Síntese do alcance validado |
| --- | --- | --- |
| 00 — Diagnóstico | [OC-00-008](oc-00-008-2026-12-14-2f00200.md) | Inventário e critérios de priorização; levantamento semântico inicial mantém suas limitações documentadas. |
| 01 — Decisões | [OC-01-007](oc-01-007-2026-12-14-2f00200.md) | Compatibilidade e sequência por lote registradas. |
| 02 — Caracterização | [OC-02-008](oc-02-008-2026-12-14-2f00200.md) | Guardas e comportamento de referência preparados antes das mudanças. |
| 03 — Piloto | [OC-03-006](oc-03-006-2026-12-14-2f00200.md) | Piloto de contratos de atualização e armazenamento validado. |
| 04 — Abstrações | [OC-04-009](oc-04-009-2026-12-14-2f00200.md) | Nove projetos de abstrações reconciliados no grafo final; sem ciclos ou destinos ausentes. |
| 05 — Tipos | [OC-05-010](oc-05-010-2026-12-14-2f00200.md) | Varredura final sem violações residuais; oito identidades públicas aninhadas verificadas e preservadas. |
| 06 — Aplicação | [OC-06-008](oc-06-008-erros-retraduziveis.md) | 4.033 unitários e 403 testes de infraestrutura de agentes por sistema; integrações selecionadas conforme registro. |
| 07 — Persistência | [OC-07-008](oc-07-008-orcamento-do-console.md) | 4.077 unitários, 403 infraestrutura e 60 integrações selecionadas em Windows e Ubuntu WSL. |
| 08 — Desktop/MVVM | [OC-08-007](oc-08-007-layout-responsivo.md) | 4.082 unitários, 403 infraestrutura e 39 integrações selecionadas por sistema. |
| 09 — Localização | [OC-09-007](oc-09-007-quinta-cultura-isolada.md) | 4.096 unitários, 403 de infraestrutura e 51 integrações por sistema. O ensaio isolado de quinta cultura passou no Windows. |
| 10 — Agentes/IA local | [OC-10-007](oc-10-007-composicao-e-guarda-do-hub.md) | 4.119 unitários, 404 infraestrutura, 33 integrações e 473 testes KapiLab selecionados por sistema; sem pesos reais. |
| 11 — Segurança/qualidade | [OC-11-006](oc-11-006-metricas-e-autorizacao.md) | Revisão de métricas, publicação e riscos residuais consolidada. |
| 12 — Validação final | [OC-12-004](oc-12-004-recuperacao-e-reversao.md) · [regressão](oc-12-002-regressao-windows-linux.md) · [desktop](oc-12-003-homologacao-desktop.md) · [grafo](oc-12-001-grafo-final.md) | Matriz final por plataforma, homologação desktop focada e recuperação/reversão em cópias sintéticas. |

## Verificações finais e compatibilidade

O grafo de produção tem 20 projetos, nove projetos de abstrações e nenhuma dependência cíclica ou destino ausente. A organização de tipos preserva as oito identidades CLR públicas aprovadas. O orquestrador executou `py -3.12 <skill-creator>/scripts/quick_validate.py <pasta-da-skill>` em cada pasta com PyYAML 6.0.3 isolado. As 16 pastas foram aprovadas. O log local está em `tmp/oc12-validation/final-skills.log`.

A regressão Release v2 executou restore travado e build Release sem avisos ou erros em Windows x64 (WinML) e Ubuntu x64 em WSL (CPU), SDK 10.0.405. Ambas as plataformas aprovaram 4.131 unitários, 404 testes de infraestrutura de agentes, 20 guardas de isolamento e layout e uma guarda do Hub. Os 16 contratos de armazenamento fazem parte da suíte unitária e também passaram como seleção focada. A união das seleções de integração aprovou 1.205 casos no Windows e 1.203 no Ubuntu, com 23 e 25 casos não executados na TRX, respectivamente. Os dois métodos Headless que oscilaram inicialmente passaram em processos separados, com a matriz visual interna integral. [Relatório da regressão](oc-12-002-regressao-windows-linux.md)

O orquestrador repetiu a seleção de isolamento, layout e Hub com `FullyQualifiedName~UnitSystemBoundaryIntegrationTests&TestCategory!=LocalModelIntegration` no build Release Windows validado. A TRX `tmp/oc12-validation/oc-12-005-guardas.trx` registra 21 aprovações. O `node scripts/check-docs-reader.cjs` aprovou 479 arquivos Markdown e 5.958 links locais e âncoras. A verificação das fichas encontrou 96 IDs únicos, dependências acíclicas e 96 estados concluídos. Astra conferiu os 13 lotes, os resultados Release, as 16 skills e os limites de homologação e reversão.

## Homologação desktop e recuperação

A homologação cobriu quadros Headless nos cenários de [OC-12-003](oc-12-003-homologacao-desktop.md) e abertura, fechamento e navegação por teclado nativos no Windows e no Ubuntu WSLg. A evidência Windows confirma que Escape devolveu o primeiro plano à janela principal. Permanecem abertos o seletor de arquivos nativo, os nomes anunciados por leitor de tela, IME, o foco no botão proprietário após Escape e o Escape com retorno de foco da modal no WSLg.

O ensaio de retorno em cópias descartáveis aprovou a leitura e recuperação da sessão v2 comum nos dois sistemas e os quatro contratos de armazenamento por plataforma. Recusou sessão futura incompatível e JSON truncado sem sobrescrever os bytes. A preferência `SchemaLearningDisabled` não é projetada pela versão anterior: a verificação operacional bloqueou o retorno antes da escrita. Essa checagem de opt-out foi operacional, não um ensaio abrangente de rollback de todo o banco. A recuperação não cobre queda durante commit, reparo físico LiteDB, MongoDB, cofre ou dados reais. Preserve cópia compatível e não rebaixe esquema em uso; detalhes em [OC-12-004](oc-12-004-recuperacao-e-reversao.md).

## Parecer

As evidências sustentam o encerramento de engenharia das 96 fichas OC, com cenários, plataformas e limitações nos registros vinculados. A matriz mantém os cenários nativos pendentes para homologação manual. O calendário e os aceites de distribuição pertencem ao [MVP](../../MVP/02-requisitos-e-estado.md).
