# OC-01-004 — Fixar critérios de decomposição

[Fase 01](../../09-Fases/fase-01.md) · [Índice](../README.md) · [kapibara-review-solid](../../skills/kapibara-review-solid/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Baixo

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-01-001](../../tasks/fase-01/OC-01-001-delimitar-contextos.md).

## Objetivo e ponto de partida

Relacionar métodos extensos e decisões de autorização às métricas de revisão.

Na revisão inicial, [AgentToolRegistry](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) está em `Application` (1272 linhas no arquivo, 6 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.Agents, Infrastructure.Agents.Tests, IntegrationTests, KapiLab, TestSupport, UnitTests. A prova de referência é [AgentToolRegistryTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/clean-code-e-solid.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Separar excesso de linhas devido a catálogo de dados de complexidade de autorização.
3. Comparar o que AgentToolRegistry oferece ao consumidor com os cenários de AgentToolRegistryTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Cada excesso tem tratamento ou justificativa de coesão.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w AgentToolRegistry -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra registrou a medição e os tratamentos por responsabilidade. Sol reproduziu os 100 membros analisados, os 40 excessos e os 29 casos de revisão obrigatória. [Evidência](../../evidencias/oc-01-004-2026-12-14-2f00200.md).
