# OC-11-005 — Validar dependências e publicação

[Fase 11](../../09-Fases/fase-11.md) · [Índice](../README.md) · [kapibara-organize-projects](../../skills/kapibara-organize-projects/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-11-001](../../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md).

## Objetivo e ponto de partida

Comparar referências transitivas e locks CPU, WinML, WinML ARM64 e CUDA onde aplicáveis.

Na revisão inicial, [AppUpdateSelector](../../../../src/EsilvaSoft.KapibaraStudio.Core/AppUpdateSelector.cs) está em `Core` (69 linhas no arquivo). Outros projetos ou pastas com menções a conferir como consumidores — Infrastructure, IntegrationTests, UnitTests. A prova de referência é [OnnxRuntimeManagedVersionGuardTests](../../../../tests/EsilvaSoft.KapibaraStudio.IntegrationTests/OnnxRuntimeManagedVersionGuardTests.cs) em `IntegrationTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../02-Arquitetura/regras-de-dependencia.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Registrar o comportamento de AppUpdateSelector antes da mudança. Executar a prova focada e complementar a caracterização se faltar o cenário abaixo.
2. Comparar dependências diretas e transitivas e registrar as variantes que o ambiente não conseguiu restaurar.
3. Confrontar os resultados observados com o contrato e documentar divergências de AppUpdateSelector. Dados sintéticos e logs sanitizados. Medições de desempenho exclusivamente locais.
4. Atualize apenas projetos afetados, regenere locks necessários e repita restore travado nas variantes disponíveis. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Sem atualização implícita de pacote ou SDK nativo em contratos e matriz de plataformas registrada.
- [x] Grafo antes e depois e justificativa por arquivo de lock.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. Integração manual fora do CI. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.IntegrationTests/EsilvaSoft.KapibaraStudio.IntegrationTests.csproj --no-build --no-restore --filter "FullyQualifiedName~OnnxRuntimeManagedVersionGuardTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Dependências e publicação local](../../evidencias/oc-11-005-dependencias-e-publicacao.md). Os quatro RIDs oficiais, o lock WinML ARM64 explícito e dois ensaios CUDA tiveram payloads produzidos e inspecionados. A execução em hardware específico e a distribuição externa ficaram fora da prova.
