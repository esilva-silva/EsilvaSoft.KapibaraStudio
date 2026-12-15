# OC-03-003 — Criar projeto Abstractions

[Fase 03](../../09-Fases/fase-03.md) · [Índice](../README.md) · [kapibara-organize-projects](../../skills/kapibara-organize-projects/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-03-002](../../tasks/fase-03/OC-03-002-caracterizar-comportamento.md).

## Objetivo e ponto de partida

Adicionar EsilvaSoft.KapibaraStudio.Updates.Abstractions à solução sob src/Abstractions e referenciar apenas Core.

Na revisão inicial, [AppUpdateAvailability](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Updates.Abstractions/AppUpdateAvailability.cs) está em `Application` (9 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, Infrastructure.System, IntegrationTests, UnitTests. A prova de referência é [AppSystemBoundaryTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AppSystemBoundaryTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/regras-de-dependencia.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AppUpdateAvailability antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Conferir referências condicionais e inventariar os caminhos de lock aplicáveis ao novo projeto.
3. Criar o projeto SDK com referência exclusiva a Core e incluir na solução. Gerar e conferir os locks das variantes pertinentes.
4. Conferir o grafo usando o projeto ainda sem tipos. Preparar as referências dos consumidores para a extração seguinte.

## Prova e aceite

- [x] Restauração com locks aplicáveis e sem infraestrutura.
- [x] Grafo antes e depois e justificativa por arquivo de lock.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AppSystemBoundaryTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — Sol criou o projeto e validou os quatro locks. Astra conferiu a dependência exclusiva a Core. O chat principal confirmou restore da solução, build e 18 testes focados. [Evidência](../../evidencias/oc-03-003-2026-12-14-2f00200.md).
