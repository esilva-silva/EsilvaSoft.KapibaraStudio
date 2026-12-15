# OC-11-004 — Medir custo de grandes volumes

[Fase 11](../../09-Fases/fase-11.md) · [Índice](../README.md) · [kapibara-review-performance](../../skills/kapibara-review-performance/SKILL.md)

**Estado** Concluída · **Prioridade** P2 · **Risco** Médio

**Responsável** Sol · **Revisão** Astra

[Dupla da skill](../README.md#subagentes) · Verificar riscos, invariantes e compatibilidade do lote antes do aceite.

**Dependências** — [OC-11-001](../../tasks/fase-11/OC-11-001-auditar-privacidade-ponta-a-ponta.md).

## Objetivo e ponto de partida

Comparar pico de memória, alocações e tempo no mesmo conjunto sintético antes e depois.

Na revisão inicial, [MongoDatabaseExportImportService](../../../../src/EsilvaSoft.KapibaraStudio.Infrastructure/MongoDatabaseExportImportService.cs) está em `Infrastructure` (1932 linhas no arquivo, 21 declarações de tipo). Outros projetos ou pastas com menções a conferir como consumidores — UnitTests. A prova de referência é [MongoDatabaseExportImportTests](../../../../tests/EsilvaSoft.KapibaraStudio.UnitTests/MongoDatabaseExportImportTests.cs) em `UnitTests`. Conferir o alcance da fixture antes de inferir cobertura.

## Execução e limites

Consultar [orientação técnica](../../07-Qualidade/desempenho-e-recursos.md) e o [checklist](../../CHECKLIST.md) antes de iniciar.

1. Selecionar builds comparáveis antes e depois da extração. Conferir equivalência funcional da saída na mesma carga sintética.
2. Fixar tamanho das entradas, aquecimento e número de repetições, medindo também uma saída cancelada.
3. Confrontar os resultados observados com o contrato e documentar divergências de MongoDatabaseExportImportService. Dados sintéticos e logs sanitizados. Medições de desempenho exclusivamente locais.
4. Relate dispersão, pico e alocações sem inferir ganho com amostra única. Nunca execute benchmarks em CI ou release. Comparar o resultado com a caracterização e revisar o diff dos consumidores.

## Prova e aceite

- [x] Relatório local apresenta ambiente, variação e justificativa das regressões sem benchmark em CI.
- [x] Relatório local reproduzível com custo e limitações.
- [x] Compatibilidade conferida e resultado registrado para cada cenário aplicável.

Após restore e build do [checklist](../../CHECKLIST.md), executar localmente o filtro de referência. A seleção vazia não comprova o critério.

```powershell
dotnet test tests/EsilvaSoft.KapibaraStudio.UnitTests/EsilvaSoft.KapibaraStudio.UnitTests.csproj --no-build --no-restore --filter "FullyQualifiedName~MongoDatabaseExportImportTests&TestCategory!=LocalModelIntegration"
node scripts/check-docs-reader.cjs
```

**Reversão** — Reverter apenas a unidade alterada e seus chamadores. Repetir a caracterização mantendo fixtures válidas, formatos e proteções existentes.

**Evidências e pendências** — [Medição manual da exportação lógica](../../evidencias/oc-11-004-exportacao-grandes-volumes.md). A saída permaneceu equivalente nas duas escalas e no cancelamento. O efeito sobre o tempo ficou inconclusivo diante da variação entre rodadas.
