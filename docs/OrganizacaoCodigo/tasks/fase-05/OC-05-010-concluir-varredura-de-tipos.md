# OC-05-010 — Concluir varredura de tipos

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-test-architecture](../../skills/kapibara-test-architecture/SKILL.md)

**Estado** Pendente · **Prioridade** P1 · **Risco** Médio

**Responsável** Luna · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-05-009](../../tasks/fase-05/OC-05-009-recompor-parciais-de-agentes.md).

## Objetivo e ponto de partida

Reprocessar produção, testes, ferramentas e experimentos mantidos, incluindo delegates e casos restantes.

Na revisão inicial, [IAppUpdateStorage](../../../../src/EsilvaSoft.KapibaraStudio.Application/IAppUpdateStorage.cs) está em `Application` (28 linhas no arquivo, 3 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.System, UnitTests. A prova de referência é [UnitSystemBoundaryIntegrationTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/UnitSystemBoundaryIntegrationTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-arquitetura.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAppUpdateStorage antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Repetir a guarda de OC-02-007 no código mantido das quatro raízes, agrupando violações por projeto.
3. Resolver os casos remanescentes em lotes independentes. Só remover uma ocorrência do inventário quando a análise confirmar sua resolução.
4. Comparar por símbolo a lista de violações com a revisão anterior e inspecionar exclusões de geradores. Executar a guarda localmente.

## Prova e aceite

- [ ] Nenhum tipo manual aninhado, arquivo multitipo ou partial manual residual, exceções geradas comprovadas.
- [ ] Relatório de violações e exceções delimitadas com prova de detecção.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~UnitSystemBoundaryIntegrationTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
