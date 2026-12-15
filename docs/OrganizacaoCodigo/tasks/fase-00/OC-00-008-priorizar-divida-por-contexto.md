# OC-00-008 — Priorizar dívida por contexto

[Fase 00](../../09-Fases/fase-00.md) · [Índice](../README.md) · [kapibara-audit-code](../../skills/kapibara-audit-code/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Baixo

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-00-002](../../tasks/fase-00/OC-00-002-contar-declaracoes-com-roslyn.md), [OC-00-003](../../tasks/fase-00/OC-00-003-identificar-parciais-manuais.md), [OC-00-004](../../tasks/fase-00/OC-00-004-rastrear-interfaces-publicas.md), [OC-00-005](../../tasks/fase-00/OC-00-005-localizar-lacunas-de-testes.md), [OC-00-006](../../tasks/fase-00/OC-00-006-auditar-idiomas-e-chaves.md), [OC-00-007](../../tasks/fase-00/OC-00-007-mapear-dados-sensiveis.md).

## Objetivo e ponto de partida

Ordenar grupos por impacto de falha, acoplamento e ausência de caracterização.

Na revisão inicial, [MainWindowViewModel](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/ViewModels/MainWindowViewModel.cs) está em `Desktop` (375 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — IntegrationTests, UnitTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../01-Diagnostico/inventario-classes.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Cruzar o número de partes com o estado compartilhado e o dano de uma falha antes de ordenar.
3. Comparar o que MainWindowViewModel oferece ao consumidor com os cenários de WorkspaceBehaviorTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Sete candidatos prioritários com sequência, riscos e provas necessárias.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w MainWindowViewModel -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra registrou a sequência de risco, os sete candidatos e as provas necessárias. Sol aprovou o recorte e as limitações. O chat principal executou 11 casos de `WorkspaceBehaviorTests` no build local existente. [Evidência](../../evidencias/oc-00-008-2026-12-14-2f00200.md).
