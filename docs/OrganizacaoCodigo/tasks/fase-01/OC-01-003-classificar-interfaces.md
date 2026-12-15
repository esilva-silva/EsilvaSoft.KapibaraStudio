# OC-01-003 — Classificar interfaces

[Fase 01](../../09-Fases/fase-01.md) · [Índice](../README.md) · [kapibara-extract-abstractions](../../skills/kapibara-extract-abstractions/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Baixo

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-01-001](../../tasks/fase-01/OC-01-001-delimitar-contextos.md).

## Objetivo e ponto de partida

Comparar criação e descarte da sessão com pontos de substituição.

Na revisão inicial, [IConsoleDatabaseSession](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Console.Abstractions/IConsoleDatabaseSession.cs) está em `Application` (10 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests, TestSupport, UnitTests. A prova de referência é [ConsoleRuntimeTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConsoleRuntimeTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/abstractions-e-contratos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Listar os membros efetivamente usados pelo criador e pelo consumidor da sessão descartável.
3. Comparar o que IConsoleDatabaseSession oferece ao consumidor com os cenários de ConsoleRuntimeTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Cada porta proposta tem motivo e proprietário do recurso.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w IConsoleDatabaseSession -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra classificou as portas por contexto e Sol conferiu os proprietários e reproduziu os 19 testes do Console. A validação concreta e os limites dos doubles ficaram documentados. [Evidência](../../evidencias/oc-01-003-2026-12-14-2f00200.md).
