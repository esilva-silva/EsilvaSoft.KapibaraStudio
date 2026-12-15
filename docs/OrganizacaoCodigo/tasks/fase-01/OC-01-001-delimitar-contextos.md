# OC-01-001 — Delimitar contextos

[Fase 01](../../09-Fases/fase-01.md) · [Índice](../README.md) · [kapibara-design-context](../../skills/kapibara-design-context/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Baixo

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-00-008](../../tasks/fase-00/OC-00-008-priorizar-divida-por-contexto.md).

## Objetivo e ponto de partida

Separar preparação de solicitações da persistência e apresentação.

Na revisão inicial, [WorkspaceService](../../../../src/EsilvaSoft.KapibaraStudio.Application/WorkspaceService.cs) está em `Application` (436 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, UnitTests. A prova de referência é [WorkspaceBehaviorTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/WorkspaceBehaviorTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/contextos-e-responsabilidades.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Desenhar o percurso de uma consulta humana da aba à apresentação e identificar quem decide o destino.
3. Comparar o que WorkspaceService oferece ao consumidor com os cenários de WorkspaceBehaviorTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] Doze contextos têm dono, entradas, saídas e consumidores.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w WorkspaceService -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Astra mapeou os 12 contextos e o percurso da consulta humana. Sol revisou a delimitação e o chat principal corrigiu as referências de sessão e cofre de produção. [Evidência](../../evidencias/oc-01-001-2026-12-14-2f00200.md).
