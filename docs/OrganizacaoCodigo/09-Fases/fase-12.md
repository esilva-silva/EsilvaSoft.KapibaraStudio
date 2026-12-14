# Fase 12 — Validação final e consolidação

[Roteiro](../ROADMAP.md) · [Fases](README.md) · [Checklist](../CHECKLIST.md)

Reconciliar contratos e resultados por plataforma. Separar automação e homologação manual. Não alterar versões do MVP.

**Entrada** — Exigir evidências de [OC-11-006](../tasks/fase-11/OC-11-006-revisar-metricas-e-duplicacoes.md). A ordem abaixo é sugerida para uma pessoa. Para trabalho independente, respeitar as dependências de cada ficha.

| Tarefa | Entrega | Prova de saída |
| --- | --- | --- |
| [OC-12-001](../tasks/fase-12/OC-12-001-reconciliar-grafo-final.md) | Reconciliar grafo final | Sem ciclos, SDK em contrato ou divisão manual pendente sem registro |
| [OC-12-002](../tasks/fase-12/OC-12-002-executar-regressao-nunit.md) | Executar regressão NUnit | Resultados por projeto e plataforma distinguem executados, ignorados, explícitos e bloqueios |
| [OC-12-003](../tasks/fase-12/OC-12-003-homologar-experiencia-desktop.md) | Homologar experiência desktop | Cada combinação tem evidência ou bloqueio explícito sem equiparar Headless a ensaio nativo |
| [OC-12-004](../tasks/fase-12/OC-12-004-ensaiar-recuperacao-e-reversao.md) | Ensaiar recuperação e reversão | Dados recuperáveis documentados e downgrade incompatível bloqueado antes de sobrescrever estado |
| [OC-12-005](../tasks/fase-12/OC-12-005-consolidar-evidencias.md) | Consolidar evidências | Todos os aceites possuem prova rastreável ou permanecem abertos sem promover release |

**Encerramento** — Conferir as 5 fichas e anexar evidências sanitizadas ao [registro](../evidencias/README.md). Se faltar uma prova, manter a fase aberta. Registrar pendências de homologação sem alterar o calendário do MVP.
