# Fase 05 — v0.14.0 — Homologação e polimento

[Índice geral](../README.md) · [Fase oficial](../../docs/MVP/fases/fase-05-v0.14.0.md)

**Situação:** fase concluída por decisão do responsável em 14/12/2026. Os checklists registram as provas executadas. [Aceite da fase](../../docs/MVP/fases/fase-05-v0.14.0.md#aceite-do-responsável).

**Objetivo:** Homologação e polimento, completando apenas lacunas do escopo vigente.

**Requisitos:** MVP-001..015. O estado dos requisitos permanece exclusivamente no [catálogo](../../docs/MVP/02-requisitos-e-estado.md).

**Dependência de entrada:** Entregas funcionais e atualização das fases anteriores verificadas nos critérios aplicáveis.

Em 16/11/2026, o responsável autorizou iniciar pela F05-T01 com as [validações nativas da Fase 04 pendentes para execução manual](../../docs/MVP/fases/fase-04-v0.13.0.md#pendências-manuais-do-responsável).

## Sequência e rastreabilidade

Consulte cada tarefa para checklist, dependências e evidências. O número determina a ordem padrão; dependências explícitas determinam os gates. Preparação não equivale a aceite da fase.

| Tarefa | Entregas oficiais | Dependências de tarefa |
| --- | --- | --- |
| [F05-T01 — Consolidar matriz de suporte e lacunas](task-01-matriz-de-suporte.md) | F05-E01 | F04-T05 |
| [F05-T02 — Homologar jornadas MongoDB e BSON](task-02-jornadas-e-bson.md) | F05-E02 | F05-T01 |
| [F05-T03 — Homologar falhas, concorrência e recuperação](task-03-falhas-e-concorrencia.md) | F05-E03 | F05-T01, F05-T02 |
| [F05-T04 — Validar acessibilidade e desktop nativo](task-04-acessibilidade-e-desktop.md) | F05-E04 | F05-T01, F05-T03 |
| [F05-T05 — Corrigir defeitos e consolidar homologação](task-05-correcoes-e-consolidacao.md) | F05-E05 | F05-T02, F05-T03, F05-T04 |

## Saída e evidências

A homologação do pacote final exige evidências para os critérios obrigatórios aplicáveis da [fase oficial](../../docs/MVP/fases/fase-05-v0.14.0.md). Falha, cenário ignorado ou ambiente ausente mantém a prova pendente. Reutilizar evidências históricas apenas no seu alcance; registrar nova execução com snapshot e ambiente próprios.

Seguir as [regras comuns](../README.md#regras-comuns-de-validação) e o [procedimento oficial](../../docs/MVP/06-validacao-e-evidencias.md). Atualizar entregas da fase a partir das evidências das tarefas; não manter cópia do estado dos requisitos neste índice.
