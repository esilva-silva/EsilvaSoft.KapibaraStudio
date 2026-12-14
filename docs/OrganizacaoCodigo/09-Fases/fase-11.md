# Fase 11 — Segurança, desempenho e qualidade

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Revisar riscos residuais e custos. Dados sintéticos e logs sanitizados. Medições de desempenho exclusivamente locais.

**Entrada** — Exigir evidências de [OC-10-007](../tasks/fase-10/OC-10-007-validar-composicao-de-agentes.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-11-001](../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md) | Auditar privacidade ponta a ponta | Nenhum marcador sensível aparece no log, snapshot ou prompt indevido |
| [OC-11-002](../tasks/fase-11/OC-11-002-revisar-arquivos-e-processos.md) | Revisar arquivos e processos | Só conteúdo confirmado é criado de forma exclusiva e arquivo preexistente permanece intacto |
| [OC-11-003](../tasks/fase-11/OC-11-003-verificar-descarte-concorrente.md) | Verificar descarte concorrente | Sem notificações após descarte ou interferência entre tokens e sem travamento |
| [OC-11-004](../tasks/fase-11/OC-11-004-medir-custo-de-grandes-volumes.md) | Medir custo de grandes volumes | Relatório local apresenta ambiente, variação e justificativa das regressões sem benchmark em CI |
| [OC-11-005](../tasks/fase-11/OC-11-005-validar-dependencias-e-publicacao.md) | Validar dependências e publicação | Sem atualização implícita de pacote ou SDK nativo em contratos e matriz de plataformas registrada |
| [OC-11-006](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md) | Revisar métricas e duplicações | Desvios revisados e nenhuma regra de permissão duplicada diverge entre caminhos |

**Encerramento** — Conferir as 6 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Validação final e consolidação](fase-12.md).
