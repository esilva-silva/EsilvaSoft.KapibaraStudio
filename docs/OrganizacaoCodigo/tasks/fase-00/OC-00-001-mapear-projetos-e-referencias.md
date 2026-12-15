# OC-00-001 — Mapear projetos e referências

[Fase 00](../../09-Fases/fase-00.md) · [Índice](../README.md) · [kapibara-audit-code](../../skills/kapibara-audit-code/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Baixo

**Responsável** Luna · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — Nenhuma. Fixar o commit analisado.

## Objetivo e ponto de partida

Ler a solução e cada ProjectReference, incluindo a fachada LocalAi sem fontes próprias.

Na revisão inicial, [App](../../../../src/EsilvaSoft.KapibaraStudio.Desktop/App.axaml.cs) está em `Desktop` (155 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Core, Infrastructure, Infrastructure.Agents, Infrastructure.Agents.Tests, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [AppSystemBoundaryTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppSystemBoundaryTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../01-Diagnostico/inventario-classes.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Conferir fontes e testes na mesma revisão e anotar divergências com o diagnóstico inicial.
2. Comparar as pastas da solução aos projetos em disco. Marcar referências transitivas e pacotes separadamente.
3. Comparar o que App oferece ao consumidor com os cenários de AppSystemBoundaryTests. Anotar a lacuna relevante para o critério de aceite.
4. Registrar a proposta, símbolos afetados e limitações da análise. Este levantamento não altera fontes ou projetos.

## Prova e aceite

- [x] 11 projetos da revisão inicial comparados com o grafo atual e diferenças explicadas.
- [x] Registro vinculado à revisão com localização do símbolo e da prova de referência.
- [x] Fontes e limitações registradas sem alterar o produto.

Comando de inspeção. A seleção vazia não comprova o critério.

```powershell
git grep -n -w App -- src tests tools
node scripts/check-docs-reader.cjs
```

**Reversão** — Retificar o levantamento mantendo a identificação da revisão anterior. Não editar fontes.

**Evidências e pendências** — Luna executou o inventário, Sol revisou o grafo e o chat principal conferiu os sete casos da fixture. Os limites de cobertura estão no [registro de 14/12/2026](../../evidencias/oc-00-001-2026-12-14-2f00200.md).
