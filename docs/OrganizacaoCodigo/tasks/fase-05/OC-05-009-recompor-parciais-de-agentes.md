# OC-05-009 — Recompor parciais de agentes

[Fase 05](../../09-Fases/fase-05.md) · [Índice](../README.md) · [kapibara-refactor-class](../../skills/kapibara-refactor-class/SKILL.md)

**Estado** Pendente · **Prioridade** P2 · **Risco** Médio

**Responsável** Astra · **Revisão** Sol

[Dupla específica desta ficha](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-05-008](../../tasks/fase-05/OC-05-008-recompor-parciais-de-interface.md).

## Objetivo e ponto de partida

Extrair colaboradores de catálogo e despacho mantendo a porta de autorização comum.

Na revisão inicial, [AgentToolRegistry](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) está em `Application` (1272 linhas no arquivo, 6 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.Agents, Infrastructure.Agents.Tests, IntegrationTests, KapiLab, TestSupport, UnitTests. A prova de referência é [AgentToolRegistryGateTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentToolRegistryGateTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/classes-e-metodos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AgentToolRegistry antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Preservar a checagem comum antes de qualquer despacho especializado, inclusive resultado em cache.
3. Implementar somente a mudança delimitada pelo objetivo e conferir o impacto nos consumidores. Manter só a declaração manual exigida por gerador. Evitar ampliar visibilidade.
4. Delegue pela fachada, execute a mesma caracterização e só retire o caminho anterior quando equivalente. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [ ] Uma declaração manual do registro e nenhum caminho contorna a política.
- [ ] Responsabilidade extraída, diferença de métricas e resultado dos cenários.
- [ ] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~AgentToolRegistryGateTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — Sem execução registrada. Preencher o [modelo](../../templates/evidencia.md) com revisão, ambiente, resultado, lacuna e próximo passo. Aplicar o [checklist comum](../../CHECKLIST.md).
