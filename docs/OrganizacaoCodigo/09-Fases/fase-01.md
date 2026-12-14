# Fase 01 — Convenções e decisões arquiteturais

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Fixar responsabilidades e critérios de revisão. Registrar exceções e motivo de reavaliação.

**Entrada** — Exigir evidências de [OC-00-008](../tasks/fase-00/OC-00-008-priorizar-divida-por-contexto.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-01-001](../tasks/fase-01/OC-01-001-delimitar-contextos.md) | Delimitar contextos | Doze contextos têm dono, entradas, saídas e consumidores |
| [OC-01-002](../tasks/fase-01/OC-01-002-definir-regras-de-referencia.md) | Definir regras de referência | Retorno de contrato para Application é rejeitado no desenho |
| [OC-01-003](../tasks/fase-01/OC-01-003-classificar-interfaces.md) | Classificar interfaces | Cada porta proposta tem motivo e proprietário do recurso |
| [OC-01-004](../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md) | Fixar critérios de decomposição | Cada excesso tem tratamento ou justificativa de coesão |
| [OC-01-005](../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md) | Definir convenções de tipos | Exemplos cobrem record, enum, delegate, privado e partial gerado |
| [OC-01-006](../tasks/fase-01/OC-01-006-definir-fronteiras-de-seguranca.md) | Definir fronteiras de segurança | Aprovação não habilita leitura de documentos nem escrita pelo agente |
| [OC-01-007](../tasks/fase-01/OC-01-007-registrar-estrategia-de-compatibilidade.md) | Registrar estratégia de compatibilidade | Checklist cobre nomes qualificados, serialização, DI e reversão |

**Encerramento** — Conferir as 7 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Caracterização e guardas](fase-02.md).
