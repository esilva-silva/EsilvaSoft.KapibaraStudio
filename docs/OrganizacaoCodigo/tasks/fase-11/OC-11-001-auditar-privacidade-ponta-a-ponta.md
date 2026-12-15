# OC-11-001 — Auditar privacidade ponta a ponta

[Fase 11](../../09-Fases/fase-11.md) · [Índice](../README.md) · [kapibara-review-security](../../skills/kapibara-review-security/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Alto

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-10-007](../../tasks/fase-10/OC-10-007-validar-composicao-de-agentes.md).

## Objetivo e ponto de partida

Inserir marcadores sintéticos em URI, erro e contexto e inspecionar saídas permitidas.

Na revisão inicial, [IAgentContextProvider](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/IAgentContextProvider.cs) está em `Application` (14 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Desktop, Infrastructure, IntegrationTests, UnitTests. A prova de referência é [AgentContextProviderRedactionTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentContextProviderRedactionTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../04-Seguranca/modelo-de-ameacas.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de IAgentContextProvider antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Usar marcadores distintos para script, documento e segredo e inspecionar separadamente os destinos sintéticos.
3. Confrontar os resultados observados com o contrato e documentar divergências de IAgentContextProvider. Dados sintéticos e logs sanitizados. Medições de desempenho exclusivamente locais.
4. Confira logs, persistência e auditoria sanitizados. Mantenha autenticação oficial e não reutilize tokens. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Nenhum marcador sensível aparece no log, snapshot ou prompt indevido.
- [x] Risco, controle observado, lacuna, severidade e teste de regressão.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~AgentContextProviderRedactionTests|FullyQualifiedName~AgentQuerySnapshotToolTests)&TestCategory!=LocalModelIntegration"
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~LocalAgentComposedRuntimeTests.ToolResultAndNativeDiagnosticStayOutOfWorkspaceSnapshotContextAndLog&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Privacidade dos diagnósticos e do contexto](../../evidencias/oc-11-001-privacidade-dos-diagnosticos.md). O timeout foi revisado em código e os ensaios foram executados com dados sintéticos.
