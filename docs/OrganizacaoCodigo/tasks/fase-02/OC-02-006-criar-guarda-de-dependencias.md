# OC-02-006 — Criar guarda de dependências

[Fase 02](../../09-Fases/fase-02.md) · [Índice](../README.md) · [kapibara-test-architecture](../../skills/kapibara-test-architecture/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-02-001](../../tasks/fase-02/OC-02-001-caracterizar-contratos-de-dominio.md).

## Objetivo e ponto de partida

Inspecionar referências, tipos exportados e assinaturas genéricas.

Na revisão inicial, [IAgentRuntime](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentRuntime.cs) está em `Application` (26 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, KapiLab, KapiLab.Tests, UnitTests. A prova de referência é [AgentArchitectureTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../05-Testes/testes-de-arquitetura.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAgentRuntime antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Testar aresta direta e SDK escondido em coleção genérica, incluindo um caso permitido de Core.
3. Implementar o cenário na suíte pertinente e confirmar que ele detecta a regressão em um caso controlado. Usar fixtures isoladas sem alterar a seleção de CI ou goldens.
4. Inclua assemblies extraídos no alcance de guardas antigas. Respeite a execução manual de IntegrationTests. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Fixture sintética detecta ciclo e SDK em assinatura indireta.
- [x] Regra, exceções delimitadas e prova de detecção.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AgentArchitectureTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sol implementou as guardas e Astra revisou o recorte. O chat principal confirmou 11 aprovações no filtro arquitetural e 15 na guarda manual. [Evidência](../../evidencias/oc-02-006-2026-12-14-2f00200.md).
