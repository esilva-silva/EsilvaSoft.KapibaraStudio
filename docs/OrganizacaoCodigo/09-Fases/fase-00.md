# Fase 00 — Diagnóstico e inventário verificável

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Reproduzir o levantamento e registrar lacunas por contexto. Somente leitura e relatórios sanitizados.

**Entrada** — Registrar revisão, ambiente e escopo de leitura. A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-00-001](../tasks/fase-00/OC-00-001-mapear-projetos-e-referencias.md) | Mapear projetos e referências | 11 projetos da revisão inicial comparados com o grafo atual e diferenças explicadas |
| [OC-00-002](../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md) | Contar declarações com Roslyn | Totais por raiz reconciliados e símbolos condicionais registrados |
| [OC-00-003](../tasks/fase-00/OC-00-003-identificar-parciais-manuais.md) | Identificar parciais manuais | Cada grupo tem lista de partes, dono do estado e destino de extração |
| [OC-00-004](../tasks/fase-00/OC-00-004-rastrear-interfaces-publicas.md) | Rastrear interfaces públicas | Cada contrato tem consumidor identificado ou justificativa para permanecer local |
| [OC-00-005](../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md) | Localizar lacunas de testes | Casos sem teste separados de casos ainda sem execução |
| [OC-00-006](../tasks/fase-00/OC-00-006-auditar-idiomas-e-chaves.md) | Auditar idiomas e chaves | Chaves ausentes, repetidas ou com argumentos divergentes têm origem e idioma |
| [OC-00-007](../tasks/fase-00/OC-00-007-mapear-dados-sensiveis.md) | Mapear dados sensíveis | Limites de confiança e provas de redação documentados sem valores reais |
| [OC-00-008](../tasks/fase-00/OC-00-008-priorizar-divida-por-contexto.md) | Priorizar dívida por contexto | Sete candidatos prioritários com sequência, riscos e provas necessárias |

**Encerramento** — Conferir as 8 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Próxima fase — [Convenções e decisões arquiteturais](fase-01.md).
