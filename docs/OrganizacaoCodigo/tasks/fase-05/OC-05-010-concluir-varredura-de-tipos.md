# OC-05-010 — Concluir varredura de tipos

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-test-architecture](../../skills/kapibara-test-architecture/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Luna · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-05-009](../../tasks/fase-05/OC-05-009-recompor-parciais-de-agentes.md).

## Objetivo e ponto de partida

Reprocessar produção, testes, ferramentas e experimentos mantidos, incluindo delegates e casos restantes.

O ponto de partida é o [inventário sintático inicial](../../evidencias/oc-02-007-baseline-tipos.md). A guarda cobre as fontes manuais de produção, testes, ferramentas e experimentos em [UnitSystemBoundaryIntegrationTestsTypeLayout](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTestsTypeLayout.cs).

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-arquitetura.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o inventário de entrada e executar as provas comportamentais correspondentes aos símbolos antes de movê-los.
2. Repetir a guarda de OC-02-007 no código mantido das quatro raízes, agrupando violações por projeto.
3. Resolver os casos remanescentes em lotes independentes. Só remover uma ocorrência do inventário quando a análise confirmar sua resolução.
4. Comparar por símbolo a lista de violações com a revisão anterior e inspecionar exclusões de geradores. Executar a guarda localmente.

## Prova e aceite

- [x] Zero violações em arquivos multitipo, tipos manuais aninhados e fragmentos manuais. Comprovar geração e preservar as oito identidades públicas permitidas pela [ADR-OC-003](../../08-Decisoes/ADR-OC-003.md).
- [x] Relatório de violações e exceções delimitadas com prova de detecção.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~UnitSystemBoundaryIntegrationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Registro dos lotes e da varredura final](../../evidencias/oc-05-010-2026-12-14-2f00200.md). A varredura completa passou no Windows e no Ubuntu WSL, com zero violações residuais e oito exceções binárias verificadas.
