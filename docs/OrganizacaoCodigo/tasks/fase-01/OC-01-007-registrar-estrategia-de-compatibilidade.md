# OC-01-007 — Registrar estratégia de compatibilidade

[Fase 01](../../09-Fases/fase-01.md) · [Índice](../README.md) · [kapibara-validate-task](../../skills/kapibara-validate-task/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Baixo

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-01-002](../../tasks/fase-01/OC-01-002-definir-regras-de-referencia.md), [OC-01-003](../../tasks/fase-01/OC-01-003-classificar-interfaces.md), [OC-01-004](../../tasks/fase-01/OC-01-004-fixar-criterios-de-decomposicao.md), [OC-01-005](../../tasks/fase-01/OC-01-005-definir-convencoes-de-tipos.md), [OC-01-006](../../tasks/fase-01/OC-01-006-definir-fronteiras-de-seguranca.md).

## Objetivo e ponto de partida

Distinguir compatibilidade de fonte, binário e dados persistidos.

Na revisão inicial, [AppVersion](../../../../src/EsilvaSoft.KapibaraStudio.Core/AppVersion.cs) está em `Core` (94 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Application, Desktop, Infrastructure, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [AppUpdateSelectorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppUpdateSelectorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../07-Qualidade/criterios-de-aceite.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Inventariar dependências de nome qualificado, serialização posicional, argumentos nomeados e reflexão.
3. Comparar o que AppVersion oferece ao consumidor com os cenários de AppUpdateSelectorTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Checklist cobre nomes qualificados, serialização, DI e reversão.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w AppVersion -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra documentou o checklist e Sol conferiu identidade, serialização, DI e reversão. Os oito casos focados passaram e a lacuna de downgrade entra na OC-02-001. [Evidência](../../evidencias/oc-01-007-2026-12-14-2f00200.md).
