# OC-04-007 — Delimitar contratos do Console

[Fase 04](../../09-Fases/fase-04.md) · [Índice](../README.md) · [kapibara-extract-abstractions](../../skills/kapibara-extract-abstractions/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-04-001](../../tasks/fase-04/OC-04-001-isolar-operacoes-acompanhadas.md).

## Objetivo e ponto de partida

Mover fronteira de criação e sessão para Console.Abstractions com descarte explícito.

Na revisão inicial, [IConsoleDatabaseSessionFactory](../../../../src/Abstractions/EsilvaSoft.KapibaraStudio.Console.Abstractions/IConsoleDatabaseSessionFactory.cs) está em `Application` (12 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests, TestSupport, UnitTests. A prova de referência é [ConsoleWorkspaceTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/ConsoleWorkspaceTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/abstractions-e-contratos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IConsoleDatabaseSessionFactory antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Desenhar a relação fábrica → sessão → consumidor, indicando a responsabilidade de encerrar a sessão.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Demonstrar consumidor e ausência de ciclos antes de criar projeto.
4. Mova o conjunto mínimo preservando nomes e identidade persistida. Compile consumidores e confira o registro DI. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Execuções humanas mantêm limites e não dependem do motor concreto.
- [x] Diff da API pública, consumidores recompilados e testes de contrato.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~ConsoleWorkspaceTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter em conjunto referências, arquivos movidos, solução e locks do lote. Recompilar todos os clientes e verificar identidades de tipos.

**Evidências e pendências** — [Limites da sessão, compatibilidade e revisão](../../evidencias/oc-04-007-2026-12-14-2f00200.md).
