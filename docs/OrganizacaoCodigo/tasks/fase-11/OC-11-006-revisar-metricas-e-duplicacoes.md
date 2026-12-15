# OC-11-006 — Revisar métricas e duplicações

[Fase 11](../../09-Fases/fase-11.md) · [Índice](../README.md) · [kapibara-review-solid](../../skills/kapibara-review-solid/SKILL.md)

**Estado** Concluída · **Prioridade** P1 · **Risco** Médio

**Responsável** Astra · **Revisão** Sol

[Dupla da skill](../README.md#subagentes) · Conferir a proposta no código e nos testes, indicando como reproduzir divergências.

**Dependências** — [OC-11-002](../../tasks/fase-11/OC-11-002-revisar-arquivos-e-processos.md), [OC-11-003](../../tasks/fase-11/OC-11-003-verificar-descarte-concorrente.md), [OC-11-004](../../tasks/fase-11/OC-11-004-medir-custo-de-grandes-volumes.md), [OC-11-005](../../tasks/fase-11/OC-11-005-validar-dependencias-e-publicacao.md).

## Objetivo e ponto de partida

Recalcular métricas e comparar trechos equivalentes por invariantes antes de compartilhar lógica.

Na revisão inicial, [AgentToolRegistry](../../../../src/EsilvaSoft.KapibaraStudio.Application/Agents/AgentToolRegistry.cs) está em `Application` (1272 linhas no arquivo, 6 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, Infrastructure.Agents, Infrastructure.Agents.Tests, IntegrationTests, KapiLab, TestSupport, UnitTests. A prova de referência é [AgentArchitectureTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/AgentArchitectureTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../03-Padroes/clean-code-e-solid.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AgentToolRegistry antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Listar pares de regras semelhantes e provar se possuem o mesmo principal, efeito e tratamento de falha.
3. Confrontar os resultados observados com o contrato e documentar divergências de AgentToolRegistry. Dados sintéticos e logs sanitizados. Medições de desempenho exclusivamente locais.
4. Priorize violações com exemplo de falha. Não introduza abstração para uma função pura sem fronteira. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Desvios revisados e divergência de autorização corrigida entre os caminhos exercitados.
- [x] Achados ordenados por risco com referência, consequência e menor correção.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "(FullyQualifiedName~AgentArchitectureTests|FullyQualifiedName~AgentToolRegistryGateTests)&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Métricas e autorização de ferramentas](../../evidencias/oc-11-006-metricas-e-autorizacao.md). A revisão registrou os desvios orientativos remanescentes e o alcance sintético da prova de autorização.
